using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Winfy.Pointer.Application;
using Winfy.Pointer.Domain;

namespace Winfy.Pointer.Infrastructure
{
    /// <summary>Troca os cursores do usuário no Windows e sabe voltar ao que havia antes.</summary>
    sealed class CursorInstaller : ICursors
    {
        const string CursorsKey = @"Control Panel\Cursors";
        const string AccessibilityKey = @"Software\Microsoft\Accessibility";
        const string SchemeName = "Meus Ponteiros";
        const uint SpiSetCursors = 0x0057,
            SpiSetCursorSize = 0x2029;

        // Ordem fixa que o Windows usa nos esquemas de cursor.
        static readonly string[] SchemeOrder =
        {
            "Arrow",
            "Help",
            "AppStarting",
            "Wait",
            "Crosshair",
            "IBeam",
            "NWPen",
            "No",
            "SizeNS",
            "SizeWE",
            "SizeNWSE",
            "SizeNESW",
            "SizeAll",
            "UpArrow",
            "Hand",
            "Pin",
            "Person",
        };
        static readonly string[] ManagedRoles = { "Arrow", "Hand", "AppStarting", "Wait" };

        readonly string cursorDir,
            backupFile;

        public CursorInstaller(string dataDir)
        {
            cursorDir = Path.Combine(dataDir, "cursores");
            backupFile = Path.Combine(dataDir, "cursores_originais.json");
        }

        /// <summary>O ponteiro do Winfy é o que está em uso no Windows.</summary>
        public bool Applied
        {
            get { return (string)Registry.GetValue(@"HKEY_CURRENT_USER\" + CursorsKey, "", null) == SchemeName; }
        }

        /// <summary>Grava os arquivos e confirma que o Windows consegue abrir cada um.</summary>
        public static Dictionary<string, string> WriteFiles(IEnumerable<CursorAsset> assets, string dir)
        {
            Directory.CreateDirectory(dir);
            var paths = new Dictionary<string, string>();
            foreach (var asset in assets)
            {
                if (Array.IndexOf(ManagedRoles, asset.Role) < 0)
                    throw new ArgumentException("Cursor desconhecido: " + asset.Role);
                string path = Path.Combine(dir, asset.FileName);
                File.WriteAllBytes(path, CursorWriter.Write(asset));
                IntPtr handle = LoadCursorFromFile(path);
                if (handle == IntPtr.Zero)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "O Windows recusou " + asset.FileName);
                DestroyCursor(handle);
                paths[asset.Role] = path;
            }
            return paths;
        }

        public void Apply(IEnumerable<CursorAsset> assets, int size)
        {
            if (size < 32 || size > 96)
                throw new ArgumentException("Tamanho de ponteiro inválido: " + size);
            var paths = WriteFiles(assets, cursorDir);
            foreach (string role in ManagedRoles)
                if (!paths.ContainsKey(role))
                    throw new ArgumentException("Faltou o cursor " + role);

            BackupOnce();
            using (var key = Registry.CurrentUser.CreateSubKey(CursorsKey))
            {
                foreach (var p in paths)
                    key.SetValue(p.Key, p.Value, RegistryValueKind.ExpandString);
                key.SetValue("", SchemeName);
                key.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                var scheme = new List<string>();
                foreach (string role in SchemeOrder)
                    scheme.Add(Convert.ToString(key.GetValue(role, "")));
                using (var schemes = key.CreateSubKey("Schemes"))
                    schemes.SetValue(SchemeName, string.Join(",", scheme.ToArray()), RegistryValueKind.ExpandString);
            }
            Reload(size);
        }

        public void Restore()
        {
            if (!File.Exists(backupFile))
                return; // nada foi trocado ainda
            var saved = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(File.ReadAllText(backupFile));
            using (var key = Registry.CurrentUser.CreateSubKey(CursorsKey))
            {
                foreach (string role in ManagedRoles)
                    key.SetValue(role, saved[role], RegistryValueKind.ExpandString);
                key.SetValue("", saved["scheme"]);
                key.SetValue("Scheme Source", int.Parse(saved["source"]), RegistryValueKind.DWord);
            }
            Reload(int.Parse(saved["size"]));
        }

        void BackupOnce()
        {
            if (File.Exists(backupFile))
                return;
            var saved = new Dictionary<string, string>();
            using (var key = Registry.CurrentUser.CreateSubKey(CursorsKey))
            {
                foreach (string role in ManagedRoles)
                    saved[role] = Convert.ToString(key.GetValue(role, "", RegistryValueOptions.DoNotExpandEnvironmentNames));
                saved["scheme"] = Convert.ToString(key.GetValue("", ""));
                saved["source"] = Convert.ToString(key.GetValue("Scheme Source", 2));
                saved["size"] = Convert.ToString(key.GetValue("CursorBaseSize", 32));
            }
            File.WriteAllText(backupFile, new JavaScriptSerializer().Serialize(saved));
        }

        static void Reload(int size)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(CursorsKey))
                key.SetValue("CursorBaseSize", size, RegistryValueKind.DWord);
            // Mantém o controle deslizante das Configurações coerente (nível 1 = 32 px, +16 px por nível).
            using (var key = Registry.CurrentUser.CreateSubKey(AccessibilityKey))
                key.SetValue("CursorSize", (size - 32) / 16 + 1, RegistryValueKind.DWord);
            // Código não documentado, o mesmo usado pelas Configurações; se falhar, o tamanho vale no próximo logon.
            SystemParametersInfo(SpiSetCursorSize, 0, new IntPtr(size), 1);
            // Só o aviso de mudança (2): com a opção de gravar perfil (1) o Windows devolve falha.
            if (!SystemParametersInfo(SpiSetCursors, 0, IntPtr.Zero, 2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadCursorFromFile(string path);

        [DllImport("user32.dll")]
        static extern bool DestroyCursor(IntPtr handle);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);
    }
}
