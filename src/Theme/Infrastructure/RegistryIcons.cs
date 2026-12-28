using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Ícones que ficam no registro: tipos de arquivo, lugares do Explorador e a pasta padrão.</summary>
    sealed class RegistryIcons
    {
        const string ShellIcons = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons";

        // Em ícones grandes o Windows desenha uma miniatura amarela da pasta. Este gerador, do próprio Windows, só trata arquivos:
        // recusa a pasta e sobra o ícone. Vale só para pastas; fotos e vídeos mantêm a miniatura.
        const string FolderThumbnail = @"Software\Classes\Directory\ShellEx\{E357FCCD-A995-4576-B01F-234630154E96}";
        const string FilesOnlyThumbnailer = "{9DBD2C50-62AD-11D0-B806-00C04FD706EC}";

        // O Bloco de Notas da Loja só tem registro no pacote. O notepad.exe do sistema abre o mesmo app e não depende da versão dele.
        static readonly string NotepadCommand = Environment.SystemDirectory + "\\notepad.exe \"%1\"";
        const string NotepadType = "Documento de Texto";
        readonly string dataDir;
        readonly bool admin;

        /// <summary>Quantos valores a última aplicação mudou de fato.</summary>
        public int Changed;

        public RegistryIcons(string dataDir, bool admin)
        {
            this.dataDir = dataDir;
            this.admin = admin;
        }

        /// <summary>Guarda no retrato o que ainda não está nele. Não altera o Windows.</summary>
        public void Snapshot(ThemeBackup backup, IEnumerable<string> types)
        {
            foreach (string type in types)
            {
                SnapshotValue(backup, TypeKey(type), "", false);
                if (!FileTypes.IsNotepad(type))
                    continue;
                SnapshotValue(backup, CommandKey(type), "", false);
                SnapshotValue(backup, @"Software\Classes\" + type, "", false);
            }
            foreach (var p in SystemPlaces.Registry(admin))
                SnapshotValue(backup, p.Key, p.Name, p.Machine);
            SnapshotValue(backup, FolderThumbnail, "", false);
            if (admin)
                foreach (string n in new[] { "3", "4" })
                    SnapshotValue(backup, ShellIcons, n, true);
        }

        void SnapshotValue(ThemeBackup backup, string key, string name, bool machine)
        {
            var now = RegistryValues.Read(key, name, machine);
            int i = backup.IconValues.FindIndex(v => v.Machine == machine && Same(v.Key, key) && v.Name == name);
            if (i < 0)
                backup.IconValues.Add(now);
            else if (!IsOurs(now.Data))
                backup.IconValues[i] = now;
        }

        /// <param name="types">Tipo de arquivo e nome do ícone.</param>
        public void Apply(string dir, Dictionary<string, string> types)
        {
            foreach (string type in types.Keys)
            {
                if (!FileTypes.IsNotepad(type))
                    continue;
                using (var k = Registry.CurrentUser.CreateSubKey(CommandKey(type)))
                    k.SetValue("", NotepadCommand);
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + type))
                    k.SetValue("", NotepadType);
            }
            foreach (var p in SystemPlaces.Registry(admin))
                using (var k = (p.Machine ? Registry.LocalMachine : Registry.CurrentUser).CreateSubKey(p.Key))
                    Put(k, p.Name, IconSet.File(dir, p.Icon) + ",0", RegistryValueKind.ExpandString);
            foreach (var pair in types)
                using (var k = Registry.CurrentUser.CreateSubKey(TypeKey(pair.Key)))
                    Put(k, "", IconSet.File(dir, pair.Value) + ",0", RegistryValueKind.String);
            string thumbnailer;
            using (var k = Registry.CurrentUser.CreateSubKey(FolderThumbnail))
            {
                thumbnailer = Convert.ToString(k.GetValue(""));
                k.SetValue("", FilesOnlyThumbnailer);
            }
            if (!Same(thumbnailer, FilesOnlyThumbnailer))
                ThumbnailCache.Clear(); // tira as miniaturas amarelas já guardadas
            if (admin)
                using (var k = Registry.LocalMachine.CreateSubKey(ShellIcons))
                    foreach (string n in new[] { "3", "4" })
                        Put(k, n, IconSet.File(dir, "pasta") + ",0", RegistryValueKind.String);
        }

        // Sem estes valores, o Explorer aberto passa para o ícone embutido e ignora qualquer tema até ser reiniciado (medido em 23/12/2026).
        // Por isso a volta aponta para a mesma pasta amarela, no arquivo de imagens do próprio Windows.
        static SavedValue WindowsFolder(SavedValue v)
        {
            return new SavedValue
            {
                Key = v.Key,
                Name = v.Name,
                Machine = v.Machine,
                Kind = "String",
                Data = Path.Combine(Environment.SystemDirectory, "imageres.dll") + ",3",
            };
        }

        /// <param name="keep">Pasta de ícones em uso: o que aponta para ela fica. Nulo desfaz tudo.</param>
        public void Restore(ThemeBackup backup, string keep)
        {
            foreach (var v in backup.IconValues.ToArray())
            {
                if (v.Machine && !admin)
                    continue;
                string now = RegistryValues.Read(v.Key, v.Name, v.Machine).Data;
                bool thumbnail = Same(v.Key, FolderThumbnail);
                if (keep != null && now != null && (IsFixed(now) || now.StartsWith(keep, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (IsOurs(now))
                    RegistryValues.Write(Same(v.Key, ShellIcons) && v.Kind == null ? WindowsFolder(v) : v);
                if (thumbnail)
                    ThumbnailCache.Clear();
                backup.IconValues.Remove(v);
            }
        }

        void Put(RegistryKey key, string name, string value, RegistryValueKind kind)
        {
            if (Same(Convert.ToString(key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)), value))
                return;
            Changed++;
            key.SetValue(name, value, kind);
        }

        bool IsOurs(string value)
        {
            return value != null && (IsFixed(value) || value.StartsWith(dataDir + "\\", StringComparison.OrdinalIgnoreCase));
        }

        // Valores do tema que não são caminho de ícone.
        static bool IsFixed(string value)
        {
            return Same(value, FilesOnlyThumbnailer) || Same(value, NotepadCommand) || value == NotepadType;
        }

        static string CommandKey(string type)
        {
            return @"Software\Classes\" + type + @"\shell\open\command";
        }

        static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static string TypeKey(string type)
        {
            if (type.Length == 0 || type.Contains("\\"))
                throw new ArgumentException("Tipo de arquivo inválido: " + type);
            return @"Software\Classes\" + type + @"\DefaultIcon";
        }
    }
}
