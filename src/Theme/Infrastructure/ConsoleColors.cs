using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>
    /// Cores do console clássico, onde o CMD abre quando não está no Terminal, como ao executar como administrador.
    /// Valem para as janelas abertas depois da troca.
    /// </summary>
    sealed class ConsoleColors : ITerminalColors
    {
        readonly string root;
        readonly Dictionary<string, int> scheme = TerminalScheme.Console();

        public ConsoleColors(string root = "Console")
        {
            this.root = root;
        }

        // A chave principal vale para todos; a de um programa só importa se já tiver cores próprias, como a do PowerShell.
        IEnumerable<KeyValuePair<string, string>> Places()
        {
            foreach (string name in scheme.Keys)
                yield return new KeyValuePair<string, string>(root, name);
            using (var main = Registry.CurrentUser.OpenSubKey(root))
            {
                if (main == null)
                    yield break;
                foreach (string program in main.GetSubKeyNames())
                {
                    string[] names;
                    using (var k = main.OpenSubKey(program))
                        names = k.GetValueNames();
                    foreach (string name in names.Select(Known).Where(n => n != null))
                        yield return new KeyValuePair<string, string>(root + "\\" + program, name);
                }
            }
        }

        string Known(string name)
        {
            return scheme.Keys.FirstOrDefault(n => n.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public void Complete(ThemeBackup backup)
        {
            foreach (var p in Places().Where(p => !backup.Values.Any(b => Same(b, p))).ToArray())
                backup.Values.Add(RegistryValues.Read(p.Key, p.Value));
        }

        static bool Same(SavedValue saved, KeyValuePair<string, string> place)
        {
            return saved.Key == place.Key && saved.Name == place.Value;
        }

        public void Write()
        {
            foreach (var p in Places().ToArray())
                RegistryValues.Put(p.Key, p.Value, scheme[p.Value]);
        }

        public void Remove(ThemeBackup backup)
        {
            foreach (var p in Places().ToArray())
            {
                var saved = backup.Values.FirstOrDefault(b => Same(b, p));
                if (saved != null && RegistryValues.Read(p.Key, p.Value).Data == scheme[p.Value].ToString()) // cor trocada depois pela pessoa fica
                    RegistryValues.Write(saved);
            }
        }
    }
}
