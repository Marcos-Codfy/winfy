using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Winfy.Common;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>
    /// Troca os ícones de atalhos. Tudo o que muda é guardado antes no retrato.
    /// Um item é "nosso" quando o ícone dele aponta para a pasta de dados; o que outro programa regravou não é desfeito.
    /// </summary>
    sealed class ShortcutIcons
    {
        readonly string dataDir,
            copies;

        /// <summary>Quantos itens a última aplicação mudou de fato.</summary>
        public int Changed;
        readonly HashSet<string> touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public ShortcutIcons(string dataDir)
        {
            this.dataDir = dataDir;
            copies = Path.Combine(dataDir, "atalhos_originais");
        }

        readonly Dictionary<string, KeyValuePair<DateTime, string>> icons = new Dictionary<string, KeyValuePair<DateTime, string>>(
            StringComparer.OrdinalIgnoreCase
        );

        /// <summary>Ícone de um atalho. Abrir o atalho é lento e cada aplicação pergunta várias vezes: só relê se o arquivo mudou.</summary>
        string IconOf(string file)
        {
            var written = File.GetLastWriteTimeUtc(file);
            KeyValuePair<DateTime, string> known;
            if (icons.TryGetValue(file, out known) && known.Key == written)
                return known.Value;
            string icon = ShellLink.Icon(file);
            icons[file] = new KeyValuePair<DateTime, string>(written, icon);
            return icon;
        }

        /// <summary>Arquivo de onde ler o logo original de um atalho.</summary>
        public string Original(ThemeBackup backup, string file)
        {
            var saved = backup == null ? null : backup.Shortcuts.FirstOrDefault(s => Same(s.Path, file));
            return saved != null && File.Exists(saved.Copy) && IsOurs(IconOf(file)) ? saved.Copy : file;
        }

        /// <summary>Guarda no retrato o que ainda não está nele. Não altera o Windows.</summary>
        public void Snapshot(ThemeBackup backup, IEnumerable<string> shortcuts)
        {
            Directory.CreateDirectory(copies);
            foreach (string file in shortcuts)
            {
                var saved = backup.Shortcuts.FirstOrDefault(s => Same(s.Path, file));
                if (saved != null && IsOurs(IconOf(file)))
                    continue;
                if (saved == null)
                    backup.Shortcuts.Add(
                        saved = new SavedShortcut
                        {
                            Path = file,
                            Copy = Path.Combine(copies, ContentHash.Of(file.ToLowerInvariant()) + Path.GetExtension(file)),
                        }
                    );
                if (File.Exists(saved.Copy))
                    File.SetAttributes(saved.Copy, FileAttributes.Normal);
                File.Copy(file, saved.Copy, true);
            }
        }

        /// <returns>Atalhos que não puderam ser alterados.</returns>
        public List<string> Apply(string dir, Dictionary<string, string> shortcuts)
        {
            var failed = new List<string>();
            foreach (var pair in shortcuts)
            {
                try
                {
                    if (Same(IconOf(pair.Key), IconSet.File(dir, pair.Value)))
                        continue;
                    Changed++;
                    var attributes = File.GetAttributes(pair.Key);
                    if ((attributes & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(pair.Key, attributes & ~FileAttributes.ReadOnly);
                    ShellLink.SetIcon(pair.Key, IconSet.File(dir, pair.Value));
                    icons.Remove(pair.Key);
                    File.SetAttributes(pair.Key, attributes);
                    Announce(pair.Key);
                }
                catch (Exception ex)
                {
                    if (
                        !(
                            ex is UnauthorizedAccessException
                            || ex is IOException
                            || ex is System.Runtime.InteropServices.COMException
                            || ex is System.ComponentModel.Win32Exception
                        )
                    )
                        throw;
                    failed.Add(pair.Key);
                }
            }
            return failed;
        }

        /// <param name="keep">Pasta de ícones em uso: o que aponta para ela fica. Nulo desfaz tudo.</param>
        public void Restore(ThemeBackup backup, string keep)
        {
            foreach (var s in backup.Shortcuts.ToArray())
            {
                if (File.Exists(s.Path))
                {
                    string icon = IconOf(s.Path);
                    if (keep != null && icon.StartsWith(keep, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (IsOurs(icon) && File.Exists(s.Copy))
                    {
                        var attributes = File.GetAttributes(s.Path);
                        File.SetAttributes(s.Path, FileAttributes.Normal);
                        icons.Remove(s.Path);
                        File.WriteAllBytes(s.Path, File.ReadAllBytes(s.Copy)); // no lugar: mantém permissões e data de criação
                        File.SetAttributes(s.Path, attributes);
                        Announce(s.Path);
                    }
                }
                backup.Shortcuts.Remove(s);
            }
        }

        void Announce(string file)
        {
            touched.Add(file);
            ShellNotice.Item(file);
        }

        /// <summary>Repete o aviso de cada atalho trocado desde a última vez.</summary>
        public void Remind()
        {
            foreach (string file in touched)
                ShellNotice.Item(file);
            touched.Clear();
        }

        bool IsOurs(string value)
        {
            return value != null && value.StartsWith(dataDir + "\\", StringComparison.OrdinalIgnoreCase);
        }

        static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
