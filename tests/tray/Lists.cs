using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Tray.Tests
{
    sealed class FakeWifi : IWifi
    {
        public event Action<string, WifiResult> Ended = delegate { };
        public event Action Scanned = delegate { };
        public WifiAccess Access { get; set; }
        public bool Refuse;
        public List<string> Log = new List<string>();
        public List<WifiNetwork> Air = new List<WifiNetwork>
        {
            Net("Fraca", 1),
            Net("Casa", 3, known: true),
            Net("Forte", 4),
            Net("Café", 2, WifiSafety.Open),
            Net("Faculdade", 4, WifiSafety.Company),
        };

        public static WifiNetwork Net(string name, int bars, WifiSafety safety = WifiSafety.Password, bool known = false)
        {
            return new WifiNetwork
            {
                Name = name,
                Bars = bars,
                Power = -100 + bars * 12,
                Safety = safety,
                Known = known,
                Method = safety == WifiSafety.Open ? 1 : 7,
            };
        }

        public WifiNetwork[] Read()
        {
            return Air.Select(n => new WifiNetwork
                {
                    Name = n.Name,
                    Bars = n.Bars,
                    Power = n.Power,
                    Safety = n.Safety,
                    Known = n.Known,
                    Connected = n.Connected,
                    Method = n.Method,
                })
                .ToArray();
        }

        public void Scan()
        {
            Log.Add("procurar");
        }

        public void Hear()
        {
            Scanned();
        }

        public bool Connect(WifiNetwork n, string password, bool automatic)
        {
            Log.Add("conectar " + n.Name);
            return !Refuse;
        }

        public void Disconnect()
        {
            foreach (var n in Air)
                n.Connected = false;
        }

        public void Forget(string name)
        {
            Log.Add("esquecer " + name);
            Air.First(n => n.Name == name).Known = false;
        }

        public void End(string name, WifiResult r)
        {
            if (r == WifiResult.Connected)
                foreach (var n in Air)
                {
                    n.Connected = n.Name == name;
                    n.Known |= n.Connected;
                }
            Ended(name, r);
        }
    }

    sealed class FakeGadgets : IGadgets, IGadgetPower
    {
        public bool Refuse;
        public GadgetPower[] Charges =
        {
            new GadgetPower
            {
                Container = "caixa 1",
                Name = "Fone",
                Battery = 60,
                Connected = true,
                Sound = true,
            },
        };

        GadgetPower[] IGadgetPower.Read()
        {
            return Charges;
        }

        public Gadget[] All =
        {
            new Gadget
            {
                Id = "1",
                Name = "Fone",
                Container = "caixa 1",
                CanConnect = true,
                Kind = GadgetKind.Sound,
            },
            new Gadget
            {
                Id = "2",
                Name = "Mouse",
                Connected = true,
                Kind = GadgetKind.Mouse,
            },
        };

        public Gadget[] Read()
        {
            return All.Select(g => new Gadget
                {
                    Id = g.Id,
                    Name = g.Name,
                    Container = g.Container,
                    CanConnect = g.CanConnect,
                    Kind = g.Kind,
                    Connected = g.Connected,
                })
                .ToArray();
        }

        public bool Connect(Gadget g, bool on)
        {
            return !Refuse;
        }
    }

    sealed class FakeSounds : IOutputs, IAppSounds
    {
        public string Now = "a";
        public bool Refuse;
        public List<string> Log = new List<string>();
        public double Level = .8;

        SoundOutput[] IOutputs.Read()
        {
            return new[]
            {
                new SoundOutput
                {
                    Id = "a",
                    Name = "Alto-falantes",
                    Device = "Realtek Audio",
                    Current = Now == "a",
                },
                new SoundOutput
                {
                    Id = "b",
                    Name = "Fones de ouvido",
                    Device = "Bluetooth",
                    Current = Now == "b",
                },
            };
        }

        public bool Choose(string id)
        {
            if (Refuse)
                return false;
            Now = id;
            return true;
        }

        AppSound[] IAppSounds.Read()
        {
            return new[]
            {
                new AppSound
                {
                    Id = "7",
                    Name = "Navegador",
                    Level = Level,
                },
                new AppSound
                {
                    Id = "0",
                    Name = "Sons do sistema",
                    Level = 1,
                    Muted = true,
                },
            };
        }

        public void Set(string id, double level, bool muted)
        {
            Log.Add(id);
            Level = level;
        }
    }

    /// <summary>Listas de Wi-Fi, Bluetooth e som com aparelhos simulados.</summary>
    static class Lists
    {
        static TrayState State()
        {
            return new TrayState { WifiOn = true };
        }

        public static void Run(Action<string, bool, object> check)
        {
            var run = new FakeRunner { Now = 1000 };
            var air = new FakeWifi();
            var wifi = new WifiService(air, run);
            wifi.Start();
            run.Drain();
            Func<string> names = () => string.Join(",", wifi.List.Select(n => n.Name));
            Action again = () =>
            {
                air.Hear();
                run.Drain();
            };
            check("redes: do sinal mais forte para o mais fraco", names() == "Faculdade,Forte,Casa,Café,Fraca", names());
            air.Air[2].Power += 4;
            again();
            check("oscilação pequena não troca ninguém de lugar", names() == "Faculdade,Forte,Casa,Café,Fraca", names());
            air.Air.Add(FakeWifi.Net("Celular", 4));
            air.Air.Last().Power = -35;
            again();
            check("rede forte que chega depois entra em cima", names().StartsWith("Celular,"), names());
            air.Air[0].Power = -40;
            again();
            check("sinal que melhora sobe", names().StartsWith("Celular,Fraca,"), names());
            air.Air[0].Power = -88;
            wifi.Held = "Casa";
            air.Air.Last().Power = -90;
            air.Air[1].Power = -95;
            var quiet = names();
            again();
            check("com uma rede aberta, nada sai do lugar", names() == quiet, names());
            var home = air.Air[1];
            air.Air.Remove(home);
            again();
            check("rede aberta não some no meio da senha", names() == quiet, names());
            wifi.Held = "";
            again();
            check("rede que saiu do ar sai da lista", !names().Contains("Casa"), names());
            air.Air.Insert(1, home);
            home.Power = -64;
            air.Air.RemoveAt(air.Air.Count - 1);
            again();
            wifi.Stop();
            wifi.Start();
            check("ao reabrir, não mostra a lista velha", wifi.List.Length == 0 && wifi.Searching, names());
            again();
            check("procura terminada", !wifi.Searching && wifi.List.Length == 5, names());
            var dice = new Random(7);
            for (int t = 0; t < 300; t++)
            {
                Func<WifiNetwork[]> some = () =>
                    Enumerable
                        .Range(0, 12)
                        .Where(_ => dice.Next(4) > 0)
                        .Select(i => new WifiNetwork
                        {
                            Name = "R" + i,
                            Power = -30 - dice.Next(65),
                            Connected = false,
                        })
                        .ToArray();
                var next = some();
                if (next.Length > 0 && t % 2 == 0)
                    next[dice.Next(next.Length)].Connected = true;
                var got = WifiService.Arrange(some(), next, "");
                bool good = got.Length == next.Length && got.Select(n => n.Name).Distinct().Count() == got.Length;
                for (int i = 0; i < got.Length; i++)
                for (int j = i + 1; j < got.Length; j++)
                    good &= !got[j].Connected && (got[i].Connected || got[j].Power - got[i].Power <= 6);
                if (!good)
                {
                    check("ordem por sinal em qualquer sequência", false, string.Join(" ", got.Select(n => n.Name + n.Power)));
                    break;
                }
            }
            var strong = wifi.List.First(n => n.Name == "Forte");
            air.Log.Clear();
            wifi.Connect(strong, "curta", true);
            run.Drain();
            check("senha curta nem é enviada", wifi.Busy == "" && air.Log.Count == 0, null);
            wifi.Connect(strong, "senha longa", true);
            check("conectando aparece na hora", wifi.Busy == "Forte", wifi.Busy);
            wifi.Connect(wifi.List[0], null, true);
            run.Drain();
            check("uma conexão por vez", air.Log.Count(l => l.StartsWith("conectar")) == 1, null);
            air.End("Casa", WifiResult.Dropped);
            run.Drain();
            check("queda da rede antiga não encerra a tentativa", wifi.Busy == "Forte", wifi.Busy);
            air.End("Forte", WifiResult.WrongPassword);
            run.Drain();
            check(
                "senha errada avisa e não fica salva",
                wifi.Busy == "" && wifi.Failed == "Forte" && wifi.Why == WifiResult.WrongPassword && air.Log.Contains("esquecer Forte"),
                null
            );
            air.Log.Clear();
            wifi.Connect(wifi.List.First(n => n.Name == "Casa"), null, true);
            run.Drain();
            air.End("Casa", WifiResult.Failed);
            run.Drain();
            check("falha numa rede salva não apaga a senha dela", wifi.Failed == "Casa" && !air.Log.Contains("esquecer Casa"), null);
            wifi.Connect(wifi.List.First(n => n.Name == "Café"), null, false);
            run.Drain();
            air.End("Café", WifiResult.Connected);
            run.Drain();
            check("conectada sobe para o topo", wifi.List[0].Name == "Café" && wifi.List[0].Connected && wifi.Failed == "", null);
            wifi.Connect(wifi.List.First(n => n.Name == "Casa"), null, true);
            run.Drain();
            run.Now += 26000;
            wifi.Tick();
            run.Drain();
            check("rede que não responde desiste", wifi.Busy == "" && wifi.Failed == "Casa", null);
            air.Refuse = true;
            wifi.Connect(wifi.List.First(n => n.Name == "Casa"), null, true);
            run.Drain();
            check("recusa do Windows avisa", wifi.Failed == "Casa" && wifi.Busy == "", null);
            wifi.Stop();
            air.Log.Clear();
            air.End("Casa", WifiResult.Connected);
            check("lista fechada não fica trabalhando", air.Log.Count == 0, null);
            check(
                "senhas válidas",
                WifiService.IsPassword("12345678")
                    && !WifiService.IsPassword("1234567")
                    && !WifiService.IsPassword(new string('g', 64))
                    && WifiService.IsPassword(new string('a', 64)),
                null
            );
            string xml = WifiProfile.Of(FakeWifi.Net("A&B <1>", 3), "x\"<&>senha", false);
            var doc = new System.Xml.XmlDocument();
            doc.LoadXml(xml);
            check(
                "perfil aceita qualquer nome e senha",
                doc.GetElementsByTagName("keyMaterial")[0].InnerText == "x\"<&>senha"
                    && doc.GetElementsByTagName("name")[0].InnerText == "A&B <1>"
                    && doc.GetElementsByTagName("connectionMode")[0].InnerText == "manual",
                null
            );
            check(
                "motivo da falha",
                WindowsWifi.Judge(0) == WifiResult.Connected
                    && WindowsWifi.Judge(0x48005) == WifiResult.WrongPassword
                    && WindowsWifi.Judge(0x38002) == WifiResult.Failed,
                null
            );

            var things = new FakeGadgets();
            var gadgets = new GadgetService(things, things, run);
            gadgets.Start();
            run.Drain();
            gadgets.Toggle(gadgets.List[1]);
            check("mouse não recebe comando de conectar", gadgets.Busy == "", null);
            gadgets.Toggle(gadgets.List[0]);
            run.Drain();
            check("fone fica conectando até responder", gadgets.Busy == "1", null);
            check("desligado, a carga guardada pelo Windows não aparece", gadgets.List[0].Battery == -1, gadgets.List[0].Battery);
            things.All[0].Connected = true;
            gadgets.Tick();
            run.Drain();
            check("fone conectado", gadgets.Busy == "" && gadgets.List[0].Connected, null);
            check("fone ligado mostra a carga", gadgets.List[0].Battery == 60, gadgets.List[0].Battery);
            check("mouse sem informação de carga não inventa", gadgets.List[1].Battery == -1, gadgets.List[1].Battery);
            gadgets.Toggle(gadgets.List[0]);
            run.Now += 16000;
            gadgets.Tick();
            run.Drain();
            check("fone que não responde avisa", gadgets.Failed == "1" && gadgets.Busy == "", null);

            var speakers = new FakeSounds();
            var sound = new SoundService(speakers, speakers, run);
            sound.Start();
            run.Drain();
            sound.Choose("b");
            check("saída muda na hora", sound.Outputs[1].Current && !sound.Outputs[0].Current && speakers.Now == "a", null);
            run.Drain();
            check("e no Windows", speakers.Now == "b", null);
            run.Now += 1000;
            speakers.Refuse = true;
            sound.Choose("a");
            run.Drain();
            check("saída recusada volta", sound.Outputs[1].Current && sound.Failed == "a", null);
            run.Now += 1000;
            speakers.Log.Clear();
            for (int i = 0; i < 20; i++)
                sound.SetLevel("7", i / 20.0);
            run.Drain();
            check("volume do programa não enche a fila", speakers.Log.Count == 1 && speakers.Level == .95, speakers.Log.Count);
            sound.SetLevel("sumiu", .5);
            run.Drain();
            check("programa que fechou é ignorado", speakers.Log.Count == 1, null);

            Rows(check);
        }

        // A lista de verdade, sem janela: rolagem, foco e itens que continuam.
        static void Rows(Action<string, bool, object> check)
        {
            var run = new FakeRunner { Now = 5000 };
            var pc = new FakePc();
            var s = new TrayService(pc.All, run, run);
            s.Poll();
            s.PanelOpened();
            run.Drain();
            var air = new FakeWifi();
            for (int i = 0; i < 12; i++)
                air.Air.Add(FakeWifi.Net("Rede " + i, 2));
            foreach (var n in air.Air)
                if (n.Bars == 2)
                    n.Power = -74;
            var wifi = new WifiService(air, run);
            var v = new WifiView(wifi, s, () => run.Now, null, () => { }, null);
            v.Start();
            run.Drain();
            var items = v.Build(15, PointF.Empty);
            var rows = items.OfType<ListRow>().ToArray();
            var area = items.OfType<ScrollArea>().First();
            check(
                "rede fraca fica guardada",
                rows.Length == 16 && items.OfType<TextButton>().Any(b => b.Name == "Mostrar 1 rede de sinal fraco"),
                rows.Length
            );
            items.OfType<TextButton>().First(b => b.Name.StartsWith("Mostrar 1")).Run();
            items = v.Build(15, PointF.Empty);
            rows = items.OfType<ListRow>().ToArray();
            check("lista mostra todas as redes", rows.Length == 17, rows.Length);
            check(
                "rede fora da área não recebe clique",
                !rows[16].Contains(new PointF(rows[16].Box.X + 5, rows[16].Box.Y + 5)),
                rows[16].Box
            );
            area.Reveal(rows[16], run.Now);
            run.Now += 1000;
            area.Fill(
                rows.Select(r => new Slot
                {
                    Item = r,
                    Wide = 21,
                    High = 3.2f,
                }),
                15,
                run.Now
            );
            check(
                "rolagem revela a última",
                rows[16].Box.Bottom <= area.Box.Bottom + 1 && rows[16].Contains(new PointF(rows[16].Box.X + 5, rows[16].Box.Y + 5)),
                rows[16].Box
            );
            for (int i = 0; i < 9; i++)
                area.Nudge(9, run.Now);
            run.Now += 1000;
            area.Fill(
                rows.Select(r => new Slot
                {
                    Item = r,
                    Wide = 21,
                    High = 3.2f,
                }),
                15,
                run.Now
            );
            check("não rola além do começo", Math.Abs(rows[0].Box.Top - area.Box.Top) < .5, rows[0].Box);
            var before = rows.First(r => r.Name == "Forte");
            before.Run();
            var again = v.Build(15, PointF.Empty);
            check("atualizar mantém o mesmo item", again.Contains(before), null);
            var field = again.OfType<TextField>().First();
            check("campo de senha já vem pronto para digitar", field.Focused, null);
            var go = again.OfType<TextButton>().First(b => b.Name == "Conectar");
            check("conectar espera a senha", !go.Enabled, null);
            foreach (char c in "segredo12\b")
                field.Type(c);
            v.Build(15, PointF.Empty);
            check("com 8 caracteres libera", go.Enabled && field.Text == "segredo1", field.Text.Length);
            field.Submit();
            check("Enter conecta", wifi.Busy == before.Name, wifi.Busy);
        }

        /// <summary>Tela pronta para a foto.</summary>
        public static IPopupView View(string name, TrayService pc, FakeRunner run)
        {
            Action no = () => { };
            if (name.StartsWith("wifi"))
            {
                var air = new FakeWifi();
                air.Air[1].Connected = true;
                for (int i = 0; i < 6; i++)
                    air.Air.Add(FakeWifi.Net("Rede " + i, i % 4 + 1));
                var s = new WifiService(air, run);
                var v = new WifiView(s, pc, () => run.Now, no, no, no);
                v.Start();
                run.Drain();
                if (name == "wifi-senha")
                {
                    var row = v.Build(15, PointF.Empty).OfType<ListRow>().First(r => r.Name == "Forte");
                    row.Run();
                    var f = v.Build(15, PointF.Empty).OfType<TextField>().First();
                    foreach (char c in "minhasenha")
                        f.Type(c);
                }
                return v;
            }
            if (name == "bluetooth")
            {
                var s = new GadgetService(new FakeGadgets(), new FakeGadgets(), run);
                var v = new GadgetView(s, pc, () => run.Now, no, no, no);
                v.Start();
                run.Drain();
                return v;
            }
            if (name == "som")
            {
                var x = new FakeSounds();
                var s = new SoundService(x, x, run);
                var v = new SoundView(s, pc, () => run.Now, no, no);
                v.Start();
                run.Drain();
                return v;
            }
            return null;
        }
    }
}
