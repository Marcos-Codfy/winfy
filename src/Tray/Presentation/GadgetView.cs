using System;
using System.Collections.Generic;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Aparelhos Bluetooth pareados.</summary>
    sealed class GadgetView : ListView
    {
        static readonly Dictionary<GadgetKind, string> Icons = new Dictionary<GadgetKind, string>
        {
            { GadgetKind.Sound, "headset" },
            { GadgetKind.Mouse, "mouse" },
            { GadgetKind.Keyboard, "keyboard" },
            { GadgetKind.Phone, "phone" },
            { GadgetKind.Computer, "screen" },
            { GadgetKind.Other, "bluetooth" },
        };
        readonly GadgetService gadgets;
        readonly TrayService pc;
        readonly Action refill,
            close;
        string asked = "";

        public GadgetView(GadgetService gadgets, TrayService pc, Func<int> clock, Action back, Action refill, Action close)
            : base("Bluetooth", back, clock)
        {
            this.gadgets = gadgets;
            this.pc = pc;
            this.refill = refill;
            this.close = close;
        }

        public override string Name
        {
            get { return "bluetooth"; }
        }

        public override void Start()
        {
            gadgets.Start();
        }

        public override void Tick()
        {
            gadgets.Tick();
        }

        public override void Stop() { }

        protected override Widget Switch()
        {
            return Keep<Toggle>("chave", t =>
            {
                t.IsOn = () => pc.State.BluetoothOn;
                t.Run = () =>
                {
                    pc.ToggleBluetooth();
                    refill();
                };
            });
        }

        protected override TextButton Foot()
        {
            return Keep<TextButton>("pe", b =>
            {
                b.Name = "Adicionar aparelho";
                b.Icon = "plus";
                b.Run = () =>
                {
                    close();
                    pc.Open(ShellTarget.Bluetooth);
                };
            });
        }

        static string Connected(Gadget g)
        {
            return g.Battery >= 0 ? "Conectado, bateria em " + g.Battery + "%"
                : g.CanConnect ? "Conectado, clique para desconectar"
                : "Conectado";
        }

        Note Say(string text)
        {
            return Keep<Note>("aviso", l => l.Text = text);
        }

        protected override IEnumerable<Slot> Rows()
        {
            if (!pc.State.HasBluetooth && pc.State.PanelKnown)
            {
                yield return Row(Say("Este computador não tem Bluetooth ativo."), 8);
                yield break;
            }
            if (!pc.State.BluetoothOn)
            {
                yield return Row(Say("Bluetooth desligado.\nUse a chave acima para ligar."), 8);
                yield break;
            }
            if (gadgets.List.Length == 0)
            {
                yield return Row(Say(gadgets.Loaded ? "Nenhum aparelho pareado ainda." : "Lendo os aparelhos…"), 8);
                yield break;
            }
            foreach (var item in gadgets.List)
            {
                var g = item;
                bool busy = gadgets.Busy == g.Id;
                yield return Row(Keep<ListRow>("aparelho " + g.Id, r =>
                    {
                        r.Icon = Icons[g.Kind];
                        r.Name = g.Name;
                        r.Busy = busy;
                        r.IsOn = () => g.Connected;
                        r.Mark = g.Connected ? "check" : "";
                        r.Detail =
                            busy ? (g.Connected ? "Desconectando…" : "Conectando…")
                            : gadgets.Failed == g.Id ? "Não respondeu. Está ligado e por perto?"
                            : asked == g.Id ? (g.Connected ? "Desligue no próprio aparelho" : "Conecta sozinho ao ligar o aparelho")
                            : g.Connected ? Connected(g)
                            : g.CanConnect ? "Clique para conectar"
                            : "Desconectado";
                        r.Run = () =>
                        {
                            r.Tell(r.Icon, !g.Connected, Clock());
                            if (g.CanConnect)
                                gadgets.Toggle(g);
                            else
                            {
                                asked = g.Id;
                                r.Shake(Clock());
                                refill();
                            }
                        };
                    }), 3.2f);
            }
        }
    }
}
