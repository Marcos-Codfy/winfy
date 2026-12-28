using System;
using System.Collections.Generic;
using System.Linq;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Redes Wi-Fi. Clicar numa rede abre as ações dela logo abaixo.</summary>
    sealed class WifiView : ListView
    {
        readonly WifiService wifi;
        readonly TrayService pc;
        readonly Action refill,
            close;
        readonly WifiActions actions;
        string chosen = "";
        bool all;

        public WifiView(WifiService wifi, TrayService pc, Func<int> clock, Action back, Action refill, Action close)
            : base("Wi-Fi", back, clock)
        {
            this.wifi = wifi;
            this.pc = pc;
            this.refill = refill;
            this.close = close;
            actions = new WifiActions(this, wifi, refill, Settings, () =>
            {
                chosen = "";
                refill();
            });
        }

        public override string Name
        {
            get { return "wifi"; }
        }

        public override void Start()
        {
            all = false;
            chosen = "";
            wifi.Start();
        }

        public override void Tick()
        {
            if (pc.State.WifiOn)
                wifi.Tick();
        }

        public override void Stop()
        {
            actions.Reset();
            wifi.Stop();
        }

        protected override Widget Switch()
        {
            return Keep<Toggle>("chave", t =>
            {
                t.IsOn = () => pc.State.WifiOn;
                t.Run = () =>
                {
                    chosen = "";
                    pc.ToggleWifi();
                    refill();
                };
            });
        }

        protected override TextButton Foot()
        {
            return Keep<TextButton>("pe", b =>
            {
                b.Name = "Mais ajustes de Wi-Fi";
                b.Icon = "cog";
                b.Run = Settings;
            });
        }

        void Settings()
        {
            close();
            pc.Open(ShellTarget.Wifi);
        }

        protected override IEnumerable<Slot> Rows()
        {
            if (!pc.State.WifiOn)
            {
                yield return Row(Say("Wi-Fi desligado.\nUse a chave acima para ligar."), 8);
                yield break;
            }
            if (wifi.Loaded && wifi.Access == WifiAccess.NoLocation)
            {
                yield return Row(Say("O Windows só mostra as redes com a localização permitida."), 5);
                yield return Row(Keep<TextButton>("local", b =>
                    {
                        b.Name = "Permitir a localização";
                        b.Main = true;
                        b.Run = () =>
                        {
                            close();
                            pc.Open(ShellTarget.Location);
                        };
                    }), 2.9f);
                yield break;
            }
            if (wifi.Loaded && wifi.Access == WifiAccess.NoCard)
            {
                yield return Row(Say("Este computador não tem uma placa de Wi-Fi ativa."), 8);
                yield break;
            }
            if (wifi.List.Length == 0)
            {
                yield return Row(Say("Procurando redes…"), 8);
                yield break;
            }
            if (pc.State.Link == NetLink.Phone)
                yield return Row(
                    Keep<Note>("usb", l =>
                        l.Text =
                            "A internet vem do celular pelo USB. Nesse caso, o Windows desliga o Wi-Fi. Para voltar a ele, desligue a ancoragem USB no celular."
                    ),
                    5
                );
            wifi.Held = chosen;
            foreach (var net in wifi.List)
            {
                if (net.Weak && !all && chosen != net.Name)
                    continue;
                var n = net;
                string k = "rede " + n.Name;
                bool open = chosen == n.Name,
                    failed = wifi.Failed == n.Name,
                    busy = wifi.Busy == n.Name;
                yield return Row(Keep<ListRow>(k, r =>
                    {
                        r.Icon = "wifi";
                        r.Name = n.Name;
                        r.Busy = busy;
                        r.Opened = open;
                        r.IsOn = () => n.Connected;
                        r.Shown = role => Bars(n.Bars, role);
                        r.Mark =
                            n.Connected ? "check"
                            : n.Safety == WifiSafety.Open ? ""
                            : "lock";
                        r.Detail =
                            busy ? "Conectando…"
                            : failed ? (wifi.Why == WifiResult.WrongPassword ? "Senha incorreta" : "Não foi possível conectar")
                            : n.Connected ? "Conectada"
                            : n.Known ? "Salva"
                            : n.Safety == WifiSafety.Open ? "Aberta, sem senha"
                            : "Protegida";
                        r.Run = () =>
                        {
                            chosen = open ? "" : n.Name;
                            actions.Reset();
                            r.Tell("wifi", true, Clock());
                            refill();
                        };
                    }), 3.2f);
                if (!open)
                    continue;
                foreach (var s in actions.For(n, k, busy, failed))
                    yield return s;
            }
            int weak = wifi.List.Count(n => n.Weak);
            if (wifi.Searching && wifi.List.Length < 3)
                yield return Row(Say("Procurando redes…"), 3);
            else if (weak > 0)
                yield return Row(Keep<TextButton>("fracas", b =>
                    {
                        b.Name =
                            all ? "Esconder as de sinal fraco"
                            : weak == 1 ? "Mostrar 1 rede de sinal fraco"
                            : "Mostrar " + weak + " redes de sinal fraco";
                        b.Run = () =>
                        {
                            all = !all;
                            refill();
                        };
                    }), 2.9f);
        }

        static double Bars(int bars, string role)
        {
            int need =
                role == "w1" ? 2
                : role == "w2" ? 3
                : role == "w3" ? 4
                : 0;
            return bars >= need ? 1 : .28;
        }

        Note Say(string text)
        {
            return Keep<Note>("aviso", l => l.Text = text);
        }
    }
}
