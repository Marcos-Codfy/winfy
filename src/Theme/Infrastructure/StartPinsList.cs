using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Winfy.Common;
using Winfy.Theme.Application;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Lista de itens fixados do menu Iniciar: lê e grava pelos meios oficiais do Windows, e confere o resultado.</summary>
    sealed class StartPinsList
    {
        const string Policy = @"Software\Policies\Microsoft\Windows\Explorer",
            Enabled = "ConfigureStartPins",
            Layout = "ConfigureStartPinsJSON";
        readonly string dataDir;
        readonly IStepLog steps;
        readonly bool admin;

        public StartPinsList(string dataDir, IStepLog steps, bool admin)
        {
            this.dataDir = dataDir;
            this.steps = steps;
            this.admin = admin;
        }

        /// <summary>Troca itens fixados sem mexer na ordem nem nos demais, pela regra oficial do Windows.</summary>
        public void Swap(Func<Dictionary<string, object>, Dictionary<string, object>> swap, string before)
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
            if (SameItems(Parse(Read()), wanted))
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
                        if (Same(Parse(Read()), pins))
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

        // Export-StartLayout é o comando do Windows para ler os itens fixados.
        public string Read()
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
    }
}
