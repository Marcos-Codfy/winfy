using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Winfy.Common;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>
    /// Ícones do tema para apps da Loja. O ícone deles fica dentro do pacote, que é protegido; por isso cada app ganha
    /// um atalho com o ícone novo, e os itens fixados passam a apontar para o atalho.
    /// </summary>
    sealed class StartMenu : IStartPins
    {
        const string FolderName = "Apps do tema";
        const string Policy = @"Software\Policies\Microsoft\Windows\Explorer",
            Enabled = "ConfigureStartPins",
            Layout = "ConfigureStartPinsJSON";
        const string LinkPrefix = @"%APPDATA%\Microsoft\Windows\Start Menu\Programs\" + FolderName + @"\";

        readonly string dataDir;
        readonly IStepLog steps;
        readonly bool admin;

        public StartMenu(string dataDir, IStepLog steps, bool admin)
        {
            this.dataDir = dataDir;
            this.steps = steps;
            this.admin = admin;
        }

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), FolderName); }
        }

        /// <summary>Cria os atalhos. Fica no começo da aplicação: o menu leva alguns segundos para conhecer um atalho novo.</summary>
        /// <param name="apps">App e arquivo de ícone.</param>
        /// <returns>Identidade do app e nome do atalho.</returns>
        public Dictionary<string, string> Prepare(Dictionary<StoreApp, string> apps)
        {
            var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (apps.Count == 0)
                return links;
            Directory.CreateDirectory(Folder);
            foreach (var pair in apps)
            {
                string name = FileName(pair.Key.name);
                if (links.Values.Contains(name, StringComparer.OrdinalIgnoreCase))
                    name = FileName(pair.Key.name + " " + ContentHash.Of(pair.Key.aumid).Substring(0, 4));
                string file = Path.Combine(Folder, name);
                // Identidade própria: com a mesma do app, o menu mostra só o original.
                if (
                    !File.Exists(file)
                    || !string.Equals(ShellLink.Icon(file), pair.Value, StringComparison.OrdinalIgnoreCase)
                    || ShellLink.AppTarget(file) != pair.Key.aumid
                )
                {
                    ShellLink.CreateForApp(file, pair.Key.aumid, OwnId(pair.Key.aumid), pair.Value);
                    ShellNotice.Item(file);
                }
                links[pair.Key.aumid] = name;
            }
            return links;
        }

        /// <summary>Faz os itens fixados usarem os atalhos do tema.</summary>
        /// <param name="links">Resultado de Prepare. Vazio desfaz tudo.</param>
        public void Apply(Dictionary<string, string> links, Task<string> pinned)
        {
            if (links.Count == 0)
            {
                Restore(pinned);
                return;
            }
            WaitKnown(links.Keys);
            SwapPins(
                pin =>
                {
                    string app = Text(pin, "packagedAppId"),
                        link;
                    return app != null && links.TryGetValue(app, out link) ? Pin("desktopAppLink", LinkPrefix + link) : pin;
                },
                pinned.Result
            );
            foreach (string old in Directory.GetFiles(Folder, "*.lnk"))
                if (!links.Values.Contains(Path.GetFileName(old), StringComparer.OrdinalIgnoreCase))
                    File.Delete(old);
        }

        /// <summary>Identidade do atalho do tema para um app.</summary>
        static string OwnId(string aumid)
        {
            return "Winfy." + ContentHash.Of(aumid);
        }

        /// <summary>O menu Iniciar já conhece o app com esta identidade?</summary>
        static bool Knows(string id)
        {
            IntPtr item;
            uint got;
            bool known = SHParseDisplayName("shell:AppsFolder\\" + id, IntPtr.Zero, out item, 0, out got) == 0;
            if (known)
                Marshal.FreeCoTaskMem(item);
            return known;
        }

        // Se a troca for pedida antes de o menu conhecer todos os atalhos, os que faltam entram depois, no fim da lista: a ordem se perde.
        void WaitKnown(IEnumerable<string> aumids)
        {
            var missing = aumids.Select(OwnId).ToList();
            var limit = Stopwatch.StartNew();
            bool waited = false;
            while (missing.Count > 0 && limit.ElapsedMilliseconds < 25000)
            {
                missing.RemoveAll(Knows);
                if (missing.Count > 0)
                {
                    waited = true;
                    Thread.Sleep(250);
                }
            }
            if (waited)
                Thread.Sleep(500);
            steps.Mark("menu conhece os atalhos" + (missing.Count > 0 ? ", menos " + missing.Count : ""));
        }

        public void Restore(Task<string> pinned)
        {
            if (!Directory.Exists(Folder))
                return;
            SwapPins(
                pin =>
                {
                    string link = Text(pin, "desktopAppLink");
                    if (link == null || !link.StartsWith(LinkPrefix, StringComparison.OrdinalIgnoreCase))
                        return pin;
                    string file = Path.Combine(Folder, link.Substring(LinkPrefix.Length));
                    string app = File.Exists(file) ? ShellLink.AppTarget(file) : null;
                    return app != null ? Pin("packagedAppId", app) : pin;
                },
                pinned.Result
            );
            foreach (string file in Directory.GetFiles(Folder, "*.lnk"))
                File.Delete(file);
            if (!Directory.EnumerateFileSystemEntries(Folder).Any(f => Path.GetFileName(f) != "desktop.ini"))
                Directory.Delete(Folder, true);
        }

        /// <summary>Troca itens fixados sem mexer na ordem nem nos demais, pela regra oficial do Windows.</summary>
        void SwapPins(Func<Dictionary<string, object>, Dictionary<string, object>> swap, string before)
        {
            var pins = Parse(before);
            if (pins.Count == 0)
                return;
            var wanted = pins.Select(swap).ToList();
            if (Same(pins, wanted))
                return;
            if (!admin)
                throw new InvalidOperationException("Abra o Winfy como administrador para trocar os itens fixados do menu Iniciar.");
            using (var k = Registry.CurrentUser.OpenSubKey(Policy))
                if (k != null && k.GetValue(Enabled) != null)
                    return; // já existe uma regra que não é nossa
            string safety = Path.Combine(dataDir, "fixados_original.json");
            if (!File.Exists(safety))
                File.WriteAllText(safety, before);
            if (SetPins(wanted))
                return;
            if (SameItems(Parse(Export()), wanted))
            {
                steps.Mark("fixados em outra ordem");
                return;
            } // todos lá: desfazer só mexeria mais
            if (!SetPins(pins))
                throw new InvalidOperationException("O menu Iniciar não aceitou os itens fixados. A lista original está em " + safety);
            throw new InvalidOperationException("O menu Iniciar não aceitou os ícones novos. Os itens fixados continuam como estavam.");
        }

        // A regra vale uma vez e sai em seguida: você continua livre para fixar e soltar itens.
        bool SetPins(List<Dictionary<string, object>> pins)
        {
            string json = new JavaScriptSerializer().Serialize(
                new Dictionary<string, object> { { "applyOnce", true }, { "pinnedList", pins } }
            );
            for (int attempt = 0; attempt < 9; attempt++) // o menu pode demorar a conhecer um atalho recém-criado
            {
                bool created;
                using (var k = Registry.CurrentUser.OpenSubKey(Policy))
                    created = k == null;
                try
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(Policy))
                    {
                        k.SetValue(Enabled, 1, RegistryValueKind.DWord);
                        k.SetValue(Layout, json, RegistryValueKind.String); // expansível quebraria as barras do JSON
                    }
                    ShellNotice.Policy();
                    for (int look = 0; look < 2; look++)
                    {
                        Thread.Sleep(look == 0 ? 900 : 400);
                        if (Same(Parse(Export()), pins))
                        {
                            steps.Mark("fixados aceitos na tentativa " + (attempt + 1) + "." + (look + 1));
                            return true;
                        }
                    }
                }
                finally
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(Policy, true))
                        if (k != null)
                        {
                            k.DeleteValue(Enabled, false);
                            k.DeleteValue(Layout, false);
                        }
                    if (created)
                        Registry.CurrentUser.DeleteSubKey(Policy, false);
                    ShellNotice.Policy();
                }
                Thread.Sleep(400);
            }
            return false;
        }

        /// <summary>Começa a ler os itens fixados em segundo plano.</summary>
        public Task<string> ReadAhead()
        {
            return Task.Run(() => Export());
        }

        // Export-StartLayout é o comando do Windows para ler os itens fixados.
        string Export()
        {
            string file = Path.Combine(dataDir, "fixados.tmp.json");
            File.Delete(file);
            var info = new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -Command \"Export-StartLayout -Path '" + file.Replace("'", "''") + "'\""
            )
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = Process.Start(info))
                if (!p.WaitForExit(20000) || !File.Exists(file))
                    throw new InvalidOperationException("Não foi possível ler os itens fixados do menu Iniciar.");
            string text = File.ReadAllText(file);
            File.Delete(file);
            return text;
        }

        static List<Dictionary<string, object>> Parse(string json)
        {
            var root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            var list = (System.Collections.IEnumerable)root["pinnedList"];
            return list.Cast<Dictionary<string, object>>().ToList();
        }

        static bool Same(List<Dictionary<string, object>> a, List<Dictionary<string, object>> b)
        {
            var json = new JavaScriptSerializer();
            return string.Equals(json.Serialize(a), json.Serialize(b), StringComparison.OrdinalIgnoreCase);
        }

        static bool SameItems(List<Dictionary<string, object>> a, List<Dictionary<string, object>> b)
        {
            var json = new JavaScriptSerializer();
            Func<List<Dictionary<string, object>>, List<Dictionary<string, object>>> sort = l =>
                l.OrderBy(p => json.Serialize(p), StringComparer.OrdinalIgnoreCase).ToList();
            return Same(sort(a), sort(b));
        }

        static Dictionary<string, object> Pin(string kind, string value)
        {
            return new Dictionary<string, object> { { kind, value } };
        }

        static string Text(Dictionary<string, object> pin, string key)
        {
            object value;
            return pin.TryGetValue(key, out value) ? value as string : null;
        }

        static string FileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, ' ');
            return name.Trim() + ".lnk";
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHParseDisplayName(string name, IntPtr context, out IntPtr item, uint ask, out uint got);
    }
}
