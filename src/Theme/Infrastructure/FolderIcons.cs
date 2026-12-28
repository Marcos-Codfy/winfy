using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Winfy.Common;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Ícones das pastas pessoais, das pastas da área de trabalho e da Lixeira.</summary>
    sealed class FolderIcons
    {
        const string Bin = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon";
        const string GitMark = "\n# Winfy: icone da pasta\ndesktop.ini\n";
        static readonly string[] BinNames = { "", "empty", "full" };
        readonly string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        public void Snapshot(ThemeBackup into)
        {
            foreach (string name in BinNames)
                if (Saved(into, name) == null)
                    into.Values.Add(RegistryValues.Read(Bin, name));
        }

        static SavedValue Saved(ThemeBackup backup, string name)
        {
            return backup.Values.FirstOrDefault(v => v.Key == Bin && v.Name == name);
        }

        /// <param name="wanted">Pasta da área de trabalho e ícone dela.</param>
        /// <param name="save">Grava o retrato antes da primeira mudança em pastas novas.</param>
        /// <returns>Quantas pastas mudaram.</returns>
        public int Apply(string dir, Dictionary<string, string> wanted, ThemeBackup backup, Action save)
        {
            ApplyBin(dir);
            var folders = SystemPlaces.Folders();
            foreach (var pair in wanted)
            {
                string child = Path.Combine(desktop, pair.Key);
                if (pair.Key == Path.GetFileName(child) && Directory.Exists(child))
                    folders[child] = pair.Value; // só filhas diretas da área de trabalho
            }
            // Todas as pastas entram na cópia de segurança antes da primeira mudança.
            var fresh = folders.Keys.Where(f => !backup.Folders.Any(b => b.Path == f)).ToList();
            foreach (string f in fresh)
                backup.Folders.Add(SnapshotFolder(f));
            if (fresh.Count > 0)
                save();
            int changed = 0;
            foreach (var pair in folders)
            {
                string folder = pair.Key,
                    icon = Path.Combine(dir, pair.Value + ".ico");
                if (!File.Exists(icon))
                    throw new ArgumentException("Ícone desconhecido: " + pair.Value);
                string ini = Path.Combine(folder, "desktop.ini");
                if (
                    File.Exists(ini)
                    && File.ReadAllText(ini, Encoding.Default).IndexOf(icon + ",0", StringComparison.OrdinalIgnoreCase) >= 0
                )
                    continue;
                if (!pair.Value.StartsWith("lugar-"))
                    changed++; // o Windows às vezes regrava as pastas pessoais, que já têm o ícone pelo registro
                SetIcon(folder, icon);
                HideFromGit(folder);
                ShellNotice.Item(folder);
            }
            return changed;
        }

        static void ApplyBin(string dir)
        {
            string empty = Path.Combine(dir, "lixeira-vazia.ico") + ",0",
                full = Path.Combine(dir, "lixeira-cheia.ico") + ",0";
            using (var k = Registry.CurrentUser.CreateSubKey(Bin))
            {
                // O Windows copia "empty" ou "full" para o valor padrão conforme a Lixeira muda.
                string current = Convert.ToString(k.GetValue("")),
                    oldEmpty = Convert.ToString(k.GetValue("empty"));
                k.SetValue("", current == oldEmpty ? empty : full, RegistryValueKind.ExpandString);
                k.SetValue("empty", empty, RegistryValueKind.ExpandString);
                k.SetValue("full", full, RegistryValueKind.ExpandString);
            }
        }

        static SavedFolder SnapshotFolder(string folder)
        {
            string ini = Path.Combine(folder, "desktop.ini");
            bool had = File.Exists(ini);
            return new SavedFolder
            {
                Path = folder,
                Attributes = (int)File.GetAttributes(folder),
                Ini = had ? Convert.ToBase64String(File.ReadAllBytes(ini)) : null,
                IniAttributes = had ? (int)File.GetAttributes(ini) : 0,
            };
        }

        public void Restore(ThemeBackup backup)
        {
            foreach (string name in BinNames)
                if (Saved(backup, name) != null)
                    RegistryValues.Write(Saved(backup, name));
            foreach (var f in backup.Folders.ToArray())
            {
                if (Directory.Exists(f.Path))
                {
                    string ini = Path.Combine(f.Path, "desktop.ini");
                    if (File.Exists(ini))
                    {
                        File.SetAttributes(ini, FileAttributes.Normal);
                        File.Delete(ini);
                    }
                    if (f.Ini != null)
                    {
                        File.WriteAllBytes(ini, Convert.FromBase64String(f.Ini));
                        File.SetAttributes(ini, (FileAttributes)f.IniAttributes);
                    }
                    var now = File.GetAttributes(f.Path) & ~(FileAttributes.ReadOnly | FileAttributes.System);
                    File.SetAttributes(f.Path, now | (FileAttributes)f.Attributes & (FileAttributes.ReadOnly | FileAttributes.System));
                    ShowToGit(f.Path);
                    ShellNotice.Item(f.Path);
                }
                backup.Folders.Remove(f);
            }
        }

        // O desktop.ini não pode aparecer como arquivo novo nos repositórios. A regra fica só na cópia local.
        static void HideFromGit(string folder)
        {
            string file = Path.Combine(folder, @".git\info\exclude");
            if (File.Exists(file) && !File.ReadAllText(file).Contains(GitMark))
                File.AppendAllText(file, GitMark);
        }

        static void ShowToGit(string folder)
        {
            string file = Path.Combine(folder, @".git\info\exclude");
            if (!File.Exists(file))
                return;
            string text = File.ReadAllText(file);
            if (text.Contains(GitMark))
                File.WriteAllText(file, text.Replace(GitMark, ""));
        }

        /// <summary>Define o ícone de uma pasta pela API oficial, que grava o desktop.ini dela.</summary>
        static void SetIcon(string folder, string iconPath)
        {
            var s = new FolderSettings
            {
                size = (uint)Marshal.SizeOf(typeof(FolderSettings)),
                mask = 0x10,
                iconFile = iconPath,
            };
            int hr = SHGetSetFolderCustomSettings(ref s, folder, 0x2);
            if (hr != 0)
                throw new Win32Exception(hr, "Não foi possível trocar o ícone de " + Path.GetFileName(folder));
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FolderSettings
        {
            public uint size,
                mask;
            public IntPtr viewId;
            public IntPtr webTemplate;
            public uint webTemplateLength;
            public IntPtr version;
            public IntPtr infoTip;
            public uint infoTipLength;
            public IntPtr clsid;
            public uint flags;

            [MarshalAs(UnmanagedType.LPWStr)]
            public string iconFile;
            public uint iconFileLength;
            public int iconIndex;
            public IntPtr logo;
            public uint logoLength;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetSetFolderCustomSettings(ref FolderSettings settings, string path, uint mode);
    }
}
