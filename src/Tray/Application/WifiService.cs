using System;
using System.Collections.Generic;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Casos de uso da lista de redes: procurar, conectar, desconectar e esquecer.</summary>
    sealed class WifiService
    {
        const int Patience = 25000,
            SlowScan = 10000,
            FastScan = 2500;
        readonly IWifi wifi;
        readonly IRunner run;
        const int Wobble = 6; // o sinal de uma rede parada oscila alguns dBm; menos que isso não troca ninguém de lugar
        bool open,
            fresh;
        int began,
            scanned;

        public WifiNetwork[] List { get; private set; }
        public WifiAccess Access { get; private set; }

        /// <summary>A primeira leitura já chegou.</summary>
        public bool Loaded { get; private set; }

        /// <summary>Rede em que uma conexão está em andamento.</summary>
        public string Busy { get; private set; }

        /// <summary>Última rede que não conectou, e por quê.</summary>
        public string Failed { get; private set; }
        public WifiResult Why { get; private set; }

        /// <summary>A primeira procura desde que a lista abriu ainda não terminou.</summary>
        public bool Searching { get; private set; }

        /// <summary>Rede aberta na tela: enquanto a pessoa escolhe ou digita a senha, nada sai do lugar.</summary>
        public string Held = "";
        public event Action Changed = delegate { };

        public WifiService(IWifi wifi, IRunner runner)
        {
            this.wifi = wifi;
            run = runner;
            List = new WifiNetwork[0];
            Busy = Failed = "";
            wifi.Scanned += () =>
                run.Screen(() =>
                {
                    Searching = false;
                    if (open)
                        Refresh();
                });
            wifi.Ended += (name, result) => run.Screen(() => Finish(name, result));
        }

        public void Start()
        {
            open = Searching = true;
            Loaded = false;
            Failed = Held = "";
            List = new WifiNetwork[0];
            Refresh();
            Scan();
        }

        public void Stop()
        {
            open = false;
        }

        /// <summary>Uma vez por segundo, com a lista aberta.</summary>
        public void Tick()
        {
            if (Busy != "" && run.Now - began > Patience)
                Finish(Busy, WifiResult.Failed);
            if (Busy == "" && run.Now - scanned > (List.Length == 0 ? FastScan : SlowScan))
                Scan();
        }

        void Scan()
        {
            scanned = run.Now;
            run.Work("procurar redes", wifi.Scan);
            if (List.Length == 0)
                Refresh();
        }

        void Refresh()
        {
            run.Work("ler redes", () =>
            {
                var list = wifi.Read();
                var access = wifi.Access;
                run.Screen(() => Take(list, access));
            });
        }

        void Take(WifiNetwork[] list, WifiAccess access)
        {
            // Durante a troca de rede o Windows às vezes devolve a lista vazia por um instante.
            if (list.Length == 0 && access == WifiAccess.Ready && Busy != "")
                return;
            List = Arrange(List, list, Busy != "" ? Busy : Held);
            Access = access;
            Loaded = true;
            Changed();
        }

        /// <summary>A conectada em cima e, depois, do sinal mais forte para o mais fraco.</summary>
        /// <param name="held">Rede aberta na tela, que segura a ordem; vazio para nenhuma.</param>
        public static WifiNetwork[] Arrange(WifiNetwork[] old, WifiNetwork[] list, string held)
        {
            if (list.Any(n => n.Connected && n.Name == held))
                held = ""; // entrou nela: pode subir para o topo
            var best = list.OrderBy(n => n.Connected ? 0 : 1)
                .ThenByDescending(n => n.Power)
                .ThenBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
            var kept = old.Select(o => list.FirstOrDefault(n => n.Name == o.Name) ?? (held != "" && o.Name == held ? o : null))
                .Where(n => n != null)
                .ToList(); // a aberta fica, mesmo se o sinal falhar por um instante
            foreach (var n in best.Where(n => !kept.Contains(n)))
            {
                int at = kept.FindIndex(k => n.Connected || !k.Connected && k.Power < n.Power);
                if (held != "" && at >= 0 && at <= kept.FindIndex(k => k.Name == held))
                    at = kept.FindIndex(k => k.Name == held) + 1; // novidade não empurra a que está aberta
                kept.Insert(at < 0 ? kept.Count : at, n);
            }
            return held != "" || Steady(kept) ? kept.ToArray() : best;
        }

        static bool Steady(List<WifiNetwork> list)
        {
            int strongest = -200;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].Connected)
                {
                    if (i != 0)
                        return false;
                    continue;
                }
                if (strongest - list[i].Power > Wobble)
                    return false;
                strongest = Math.Max(strongest, list[i].Power);
            }
            return true;
        }

        /// <summary>A senha de rede WPA tem de 8 a 63 caracteres, ou 64 em hexadecimal.</summary>
        public static bool IsPassword(string text)
        {
            return text.Length >= 8 && text.Length <= 63 || text.Length == 64 && text.All(Uri.IsHexDigit);
        }

        /// <param name="password">Nulo para rede salva ou aberta.</param>
        public void Connect(WifiNetwork network, string password, bool automatic)
        {
            if (Busy != "" || network.Safety == WifiSafety.Password && !network.Known && (password == null || !IsPassword(password)))
                return;
            Busy = network.Name;
            Failed = "";
            began = run.Now;
            fresh = !network.Known;
            Changed();
            run.Work("conectar rede", () =>
            {
                bool sent = false;
                try
                {
                    sent = wifi.Connect(network, password, automatic);
                }
                finally
                {
                    if (!sent)
                        run.Screen(() => Finish(network.Name, WifiResult.Failed));
                }
            });
        }

        public void Disconnect()
        {
            run.Work("desconectar rede", () =>
            {
                wifi.Disconnect();
                Refresh();
            });
        }

        public void Forget(string name)
        {
            run.Work("esquecer rede", () =>
            {
                wifi.Forget(name);
                Refresh();
            });
        }

        void Finish(string name, WifiResult result)
        {
            if (result == WifiResult.Dropped)
            {
                if (open)
                    Refresh();
                return;
            } // troca de rede: a antiga cai antes de a nova entrar
            if (Busy != name)
            {
                if (open)
                    Refresh();
                return;
            }
            Busy = "";
            if (result != WifiResult.Connected)
            {
                Failed = name;
                Why = result;
                if (fresh)
                    Forget(name); // senha errada não fica salva
            }
            Refresh();
            Changed();
        }
    }
}
