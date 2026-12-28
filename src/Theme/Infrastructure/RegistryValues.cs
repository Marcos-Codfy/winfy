using System;
using Microsoft.Win32;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Lê, grava e desfaz valores do registro, inclusive os que não existiam antes.</summary>
    static class RegistryValues
    {
        public static SavedValue Read(string key, string name, bool machine = false)
        {
            var saved = new SavedValue
            {
                Key = key,
                Name = name,
                Machine = machine,
            };
            using (var k = Root(machine).OpenSubKey(key))
            {
                object value = k == null ? null : k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (value == null)
                {
                    saved.Missing = FirstMissing(key, machine);
                    return saved;
                } // só serve para apagar o que o tema criar
                var kind = k.GetValueKind(name);
                saved.Kind = kind.ToString();
                saved.Data = kind == RegistryValueKind.Binary ? Convert.ToBase64String((byte[])value) : Convert.ToString(value);
            }
            return saved;
        }

        static RegistryKey Root(bool machine)
        {
            return machine ? Registry.LocalMachine : Registry.CurrentUser;
        }

        static string FirstMissing(string key, bool machine)
        {
            string path = "";
            foreach (string part in key.Split('\\'))
            {
                path = path == "" ? part : path + "\\" + part;
                using (var k = Root(machine).OpenSubKey(path))
                    if (k == null)
                        return path;
            }
            return null;
        }

        // Apaga só as chaves que o tema criou, e só se continuam vazias.
        static void RemoveEmptyKeys(SavedValue saved)
        {
            if (saved.Missing == null)
                return;
            for (string path = saved.Key; path.Length >= saved.Missing.Length; path = path.Substring(0, path.LastIndexOf('\\')))
            {
                using (var k = Root(saved.Machine).OpenSubKey(path))
                    if (k != null && (k.ValueCount > 0 || k.SubKeyCount > 0))
                        return;
                Root(saved.Machine).DeleteSubKey(path, false);
            }
        }

        public static void Write(SavedValue saved)
        {
            if (saved.Kind == null)
            {
                using (var k = Root(saved.Machine).OpenSubKey(saved.Key, true))
                    if (k != null)
                        k.DeleteValue(saved.Name, false);
                RemoveEmptyKeys(saved);
                return;
            }
            var kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), saved.Kind);
            object value = saved.Data;
            if (kind == RegistryValueKind.DWord)
                value = int.Parse(saved.Data);
            else if (kind == RegistryValueKind.Binary)
                value = Convert.FromBase64String(saved.Data);
            else if (kind != RegistryValueKind.String && kind != RegistryValueKind.ExpandString)
                throw new NotSupportedException("Tipo de registro não previsto: " + kind);
            using (var k = Root(saved.Machine).CreateSubKey(saved.Key))
                k.SetValue(saved.Name, value, kind);
        }

        /// <returns>Verdadeiro se o valor era outro.</returns>
        public static bool Put(string key, string name, int value)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(key))
            {
                if (Equals(k.GetValue(name), value))
                    return false;
                k.SetValue(name, value, RegistryValueKind.DWord);
                return true;
            }
        }
    }
}
