using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Bar.Domain;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Tray.Tests
{
    static class Tests
    {
        static int ok,
            bad;

        static void Check(string name, bool pass, object seen = null)
        {
            if (pass)
                ok++;
            else
            {
                bad++;
                Console.WriteLine("FALHOU " + name + " -> " + seen);
            }
        }

        static int Main(string[] a)
        {
            if (a.Length == 4)
            {
                Photo(a[0], a[1], a[2], a[3]);
                return 0;
            }
            var volume = new DefaultVolume(new CoreAudioOutputs()); // só leitura, no Windows de verdade: as duas partes de som no mesmo processo
            Check(
                "volume e lista de saídas convivem",
                volume.Level >= 0 && new WindowsOutputs().Read() != null && new WindowsGadgets().Read() != null
            );
            Matte();
            Rules();
            NetTests.Run((n, p) => Check(n, p));
            VolumeTests.Run((n, p) => Check(n, p));
            NoticeTests.Run((n, p) => Check(n, p));
            Service();
            Lists.Run(Check);
            CalendarTests.Run(Check);
            MediaTests.Run((n, p) => Check(n, p));
            MotionTests.Run((n, p) => Check(n, p));
            StateTests.Run((n, p) => Check(n, p));
            HiddenTests.Run((n, p) => Check(n, p), Path.GetTempPath());
            LookTests.Run((n, p) => Check(n, p), File.ReadAllText(a[0]));
            foreach (string file in a)
                Looks(file);
            Console.WriteLine(ok + " ok, " + bad + " falhas");
            return bad;
        }

        static void Matte()
        {
            const int ground = 0x212121;
            const int w = 120;
            Check("fundo da barra some", IconMatte.Pixel(0x242020, ground) == 0);
            Check("ícone mantém a cor cheia", IconMatte.Pixel(0xFF6B00, ground) == unchecked((int)0xFFFF6B00));
            uint film = (uint)IconMatte.Pixel(0x2F2F2F, ground);
            Check("realce do botão fica como película", film >> 24 > 0 && film >> 24 < 40);
            for (int g = 0; g < 256; g += 5)
            for (int v = 0; v < 256; v += 5)
            {
                uint p = (uint)IconMatte.Pixel(v * 0x10101, g * 0x10101),
                    a = p >> 24;
                if ((p >> 16 & 255) > a || (p >> 8 & 255) > a || (p & 255) > a)
                {
                    Check("cor nunca passa da transparência " + v + " sobre " + g, false);
                    return;
                }
            }
            // Duas ilhas pequenas e um vão preto maior que elas, como na barra do segundo monitor.
            var bar = new int[w * 10];
            var left = new System.Drawing.Rectangle(0, 0, 30, 10);
            var right = new System.Drawing.Rectangle(100, 0, 20, 10);
            for (int i = 0; i < bar.Length; i++)
                bar[i] = i % w < 30 || i % w >= 100 ? ground : 0;
            bar[5 * w + 10] = bar[5 * w + 110] = 0xFF6B00;
            bar[5 * w + 60] = 0xFFFFFF; // algo fora das ilhas
            var both = new[] { left, right };
            var clean = new int[w * 10];
            Check("vão preto entre as ilhas não conta como fundo", IconMatte.Pixel(ground, IconMatte.Ground(bar, w, both)) == 0);
            Check("primeiro recorte muda a imagem", IconMatte.Cut(bar, w, both, clean));
            Check(
                "nas duas ilhas só sobra o ícone",
                clean.Count(c => c != 0) == 2 && clean[5 * w + 10] == clean[5 * w + 110] && clean[5 * w + 60] == 0
            );
            Check("recorte igual não conta como mudança", !IconMatte.Cut(bar, w, both, clean));
            Check("ilha que saiu some do recorte", IconMatte.Cut(bar, w, new[] { left }, clean) && clean.Count(c => c != 0) == 1);
            var icons = new int[w * 10];
            Action<int, int> put = (from, to) =>
            {
                for (int y = 0; y < 10; y++)
                for (int x = from; x < to; x++)
                    icons[y * w + x] = -1;
            };
            put(10, 21);
            put(23, 34);
            put(54, 80);
            var all = new System.Drawing.Rectangle(0, 0, w, 10);
            Check(
                "Iniciar: as duas colunas são um ícone só",
                IconMatte.Nearest(icons, w, all, 30, 5, 26) == new System.Drawing.Rectangle(10, 0, 24, 10)
            );
            Check("sem ícone por perto não inventa", IconMatte.Nearest(icons, w, all, 110, 5, 26).IsEmpty);
        }

        static void Rules()
        {
            Check("contraste máximo", Math.Abs(Contrast.Ratio(0, 0xFFFFFF) - 21) < .01);
            Check("contraste é simétrico", Contrast.Ratio(0x7b2cbf, 0xFFFFFF) == Contrast.Ratio(0xFFFFFF, 0x7b2cbf));
            foreach (var e in new[] { Ease.Out, Ease.Spring, Ease.Grow, Ease.In })
                Check("curva começa em 0 e termina em 1", e.At(-1) == 0 && e.At(0) == 0 && e.At(1) == 1 && e.At(9) == 1);
            Check("mola passa do ponto", Enumerable.Range(1, 99).Any(i => Ease.Spring.At(i / 100.0) > 1.02));
            var g = new Glide(0);
            g.Go(10, 100, 200, Ease.Out);
            double half = g.At(150);
            g.Go(0, 150, 200, Ease.Out);
            Check("mudar no meio não dá salto", Math.Abs(g.At(150) - half) < 1e-9 && half > 0, half);
            Check("deslize termina", !g.Moving(350) && g.At(350) == 0);
            foreach (
                string icon in new[]
                {
                    "wifi",
                    "sound",
                    "sun",
                    "plane",
                    "project",
                    "camera",
                    "tasks",
                    "bell",
                    "chevron",
                    "cog",
                    "inexistente",
                }
            )
            {
                int end = IconMotion.Length(icon);
                var p = IconMotion.At(icon, "move", true, end);
                var q = IconMotion.At(icon, "move", true, end - 1);
                Check(
                    "ícone " + icon + " volta ao lugar",
                    p.ScaleX == 1
                        && p.X == 0
                        && p.Opacity == 1
                        && Math.Abs(q.ScaleX - 1) < .06
                        && Math.Abs(q.X) < .06
                        && Math.Abs(q.Angle) < 6,
                    q.ScaleX + " " + q.X + " " + q.Angle
                );
            }
            foreach (string icon in new[] { "sun", "sound" })
            foreach (string role in new[] { "move", "w1", "w2", "horn", "mute", "" })
                for (int i = 0; i <= 10; i++)
                {
                    var l = IconMotion.Level(icon, role, i / 10.0);
                    Check(
                        "ícone acompanha o valor sem sumir nem estourar",
                        l.ScaleX > .5 && l.ScaleX <= 1.05 && l.Opacity >= 0 && l.Opacity <= 1,
                        icon + role + i
                    );
                }
            Check(
                "ondas do som acendem com o volume",
                IconMotion.Level("sound", "w2", .2).Opacity == 0 && IconMotion.Level("sound", "w2", 1).Opacity == 1
            );
            var when = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
            Check(
                "luz noturna: liga e desliga",
                NightLightRecord.IsOn(NightLightRecord.Make(true, when)) == true
                    && NightLightRecord.IsOn(NightLightRecord.Make(false, when)) == false
            );
            var native = "43-42-01-00-0A-02-01-00-2A-06-C0-EB-C0-D8-06-2A-2B-0E-05-43-42-01-00-00-00-00-00"
                .Split('-')
                .Select(x => Convert.ToByte(x, 16))
                .ToArray();
            Check("luz noturna: lê o formato do Windows", NightLightRecord.IsOn(native) == false);
            Check(
                "luz noturna: formato estranho não é gravado",
                NightLightRecord.IsOn(null) == null
                    && NightLightRecord.IsOn(new byte[40]) == null
                    && NightLightRecord.IsOn(native.Take(12).ToArray()) == null
            );
            var shot = Enumerable.Repeat(0x2C2C2C, 256).ToArray();
            for (int i = 0; i < 6; i++)
                shot[8 * 16 + 5 + i] = 0xFFFFFF;
            shot[9 * 16 + 5] = 0x959595;
            var cutOut = IconCutout.From(" Teste ", 0, 16, shot);
            Check(
                "ícone sai do fundo",
                cutOut.Name == "Teste"
                    && cutOut.Plain
                    && cutOut.Pixels[0] == 0
                    && cutOut.Pixels[8 * 16 + 5] == unchecked((int)0xFFFFFFFF)
                    && (cutOut.Pixels[9 * 16 + 5] >> 24 & 255) > 90
                    && (cutOut.Pixels[9 * 16 + 5] & 255) > 240
            );
            for (int i = 0; i < 6; i++)
                shot[8 * 16 + 5 + i] = 0xE02020;
            Check("ícone colorido mantém a cor", !IconCutout.From("x", 0, 16, shot).Plain);
            double nx,
                ny;
            Check(
                "borda a zero",
                Math.Abs(GlassLens.Distance(100, 22, 200, 44, 22, out nx, out ny) + 22) < .01
                    && Math.Abs(GlassLens.Distance(0, 22, 200, 44, 22, out nx, out ny)) < .01
                    && nx == -1
            );
            Check("miolo sem distorção", GlassLens.Bend(-20, 18, 26) == 0 && GlassLens.Bend(0, 18, 26) == 13);
        }

        static TrayService New(FakePc pc, FakeRunner run)
        {
            var s = new TrayService(pc.All, run, run);
            s.Poll();
            s.PanelOpened();
            run.Drain();
            return s;
        }

        static void Service()
        {
            var pc = new FakePc();
            var run = new FakeRunner { Now = 1000 };
            var s = New(pc, run);
            var told = new List<string>();
            var refused = new List<string>();
            s.Told += (i, on) => told.Add(i + on);
            s.Refused += refused.Add;
            Check(
                "leitura inicial",
                s.State.WifiOn
                    && s.State.Battery == 82
                    && s.State.Volume == .6
                    && s.State.Title == "Uma música"
                    && s.State.Language == "POR"
            );
            Check("primeira leitura não anima", told.Count == 0, string.Join(",", told));

            s.ToggleBluetooth();
            Check("tela muda antes do computador", s.State.BluetoothOn && !pc.On[RadioKind.Bluetooth]);
            run.Now += 3000;
            run.Drain();
            Check("computador recebe", pc.On[RadioKind.Bluetooth] && told.Contains("bluetoothTrue"));

            pc.Refuse = true;
            s.ToggleWifi();
            run.Now += 10;
            run.Drain();
            Check(
                "recusa volta ao valor real",
                s.State.WifiOn && refused.SequenceEqual(new[] { "wifi" }),
                s.State.WifiOn + " " + string.Join(",", refused)
            );
            pc.Refuse = false;

            run.Now += 3000;
            s.ToggleAirplane();
            run.Drain();
            Check("avião desliga tudo", s.State.Airplane && !pc.On[RadioKind.Wifi] && !pc.On[RadioKind.Bluetooth]);
            run.Now += 3000;
            s.ToggleAirplane();
            run.Drain();
            Check("avião religa o que estava ligado", !s.State.Airplane && pc.On[RadioKind.Wifi] && pc.On[RadioKind.Bluetooth]);
            run.Now += 3000;
            pc.On[RadioKind.Bluetooth] = false;
            s.Poll();
            run.Drain();
            s.ToggleAirplane();
            run.Drain();
            run.Now += 3000;
            s.ToggleAirplane();
            run.Drain();
            Check("avião não liga o que estava desligado", pc.On[RadioKind.Wifi] && !pc.On[RadioKind.Bluetooth]);

            run.Now += 3000;
            pc.Log.Clear();
            for (int i = 1; i <= 20; i++)
                s.SetVolume(i / 20.0);
            run.Drain();
            Check("arrastar não enche a fila", pc.Log.Count(l => l.StartsWith("volume")) == 1 && pc.Sound == 1, pc.Log.Count);
            s.SetVolume(.3);
            pc.Sound = .9;
            pc.Turn(.9);
            run.Drain();
            Check("leitura antiga não puxa o controle", s.State.Volume == .3, s.State.Volume);
            run.Now += 1000;
            pc.Turn(.42);
            run.Drain();
            Check("tecla de volume atualiza", s.State.Volume == .42, s.State.Volume);
            s.SetVolume(7);
            Check("volume nunca passa de 100%", s.State.Volume == 1);
            s.SetVolume(-3);
            Check("nem fica negativo", s.State.Volume == 0 && s.State.Shown("sound", "mute") == 1);
            s.ToggleMute();
            s.SetVolume(.5);
            run.Drain();
            Check("mexer no volume tira do mudo", !s.State.Muted && !pc.Mute);

            pc.NoBluetooth = true;
            run.Now += 3000;
            pc.Log.Clear();
            s.ToggleAirplane();
            run.Drain();
            Check("sem Bluetooth, avião não reclama", refused.Count == 1 && !pc.Log.Any(l => l.StartsWith("Bluetooth")));
            run.Now += 3000;
            told.Clear();
            s.ToggleEnergySaver();
            Check("economia muda na tela na hora", s.State.EnergySaver == true && pc.Saver.Now == false && told.Contains("leafTrue"));
            run.Drain();
            Check(
                "economia liga de verdade, sem abrir as Configurações",
                pc.Saver.Now == true && !pc.Log.Any(l => l.StartsWith("abrir")),
                string.Join(",", pc.Log)
            );
            run.Now += 3000;
            s.ToggleEnergySaver();
            s.ToggleNightLight();
            run.Drain();
            Check("economia desliga e luz noturna liga", pc.Saver.Now == false && pc.Night.Now == true);
            run.Now += 3000;
            pc.Night.Refuse = true;
            refused.Clear();
            s.ToggleNightLight();
            run.Drain();
            Check(
                "luz noturna recusada volta ao real",
                s.State.NightLight == true && refused.SequenceEqual(new[] { "night" }),
                s.State.NightLight
            );
            run.Now += 3000;
            pc.Saver.Now = null;
            s.PanelOpened();
            run.Drain();
            s.ToggleEnergySaver();
            run.Drain();
            Check("sem economia no PC, abre a página certa", pc.Log.Contains("abrir EnergySaver"));

            var pc2 = new FakePc();
            var run2 = new FakeRunner { Now = 1000 };
            pc2.Saver.Now = false;
            var s2 = new TrayService(pc2.All, run2, run2);
            Check("antes da primeira leitura, nada é dado como lido", !s2.State.PanelKnown && s2.State.Brightness < 0);
            s2.ToggleEnergySaver();
            run2.Drain();
            Check("clique antes da leitura liga em vez de abrir a página", pc2.Saver.Now == true && !pc2.Log.Contains("abrir EnergySaver"));
            Check("depois do clique, o painel mostra o real", s2.State.PanelKnown && s2.State.EnergySaver == true);
            told.Clear();
            pc.Lang = "ENG";
            run.Now += 3000;
            s.Poll();
            run.Drain();
            Check("troca de idioma avisa uma vez", told.Count(t => t == "languageTrue") == 1);
        }

        static void Looks(string file)
        {
            string id = Path.GetFileNameWithoutExtension(file);
            var look = TrayLookFile.Read(File.ReadAllText(file));
            foreach (var art in look.Icons.Values)
            foreach (var p in art.Parts)
                using (var g = VectorPath.Parse(p.Path))
                {
                    var b = g.GetBounds();
                    Check(
                        id + ": desenho " + art.Name + " dentro da grade",
                        b.Left > -1 && b.Top > -1 && b.Right < art.Width + 2 && b.Bottom < 25 && b.Width + b.Height > 0,
                        b
                    );
                }
            foreach (int behind in new[] { 0xFFFFFF, 0, 0x7b2cbf, 0xff6b00, 0xccff00, 0x00f5d4, 0x808080 })
            foreach (double lift in new[] { 0, look.Lift })
            {
                var under = new[] { behind };
                double alpha = Contrast.SafeAlpha(under, look, lift);
                Check(id + " texto sobre " + behind.ToString("x6"), Contrast.Worst(under, look.Tint, alpha, lift, look.Ink) >= 4.5, alpha);
                Check(
                    id + " ícones sobre " + behind.ToString("x6"),
                    look.Tones.All(t => Contrast.Worst(under, look.Tint, alpha, lift, t) >= 3),
                    alpha
                );
            }
            Check(
                id + " botões ligados",
                look.On.All(c => Contrast.Ratio(c, look.OnInk) >= 4.5),
                string.Join(",", look.On.Select(c => Contrast.Ratio(c, look.OnInk).ToString("0.0")))
            );
        }

        static HiddenIcon[] Samples()
        {
            return Enumerable
                .Range(0, 5)
                .Select(n =>
                {
                    var px = new int[256];
                    for (int i = 0; i < 256; i++)
                        if (Math.Abs(i % 16 - 8) + Math.Abs(i / 16 - 8) < 4 + n)
                            px[i] = n == 4 ? unchecked((int)0xFFE04040) : unchecked((int)0xFFFFFFFF);
                    return new HiddenIcon
                    {
                        Name = "Programa " + n,
                        Size = 16,
                        Pixels = px,
                        Plain = n != 4,
                    };
                })
                .ToArray();
        }

        // Painel desenhado por cima de um papel de parede, sem abrir janela.
        static void Photo(string lookFile, string wall, string view, string output)
        {
            var look = TrayLookFile.Read(File.ReadAllText(lookFile));
            var run = new FakeRunner { Now = 1000 };
            var pc = new FakePc();
            var s = New(pc, run);
            pc.On[RadioKind.Bluetooth] = true;
            s.PanelOpened();
            run.Drain();
            const float em = 15;
            const int m = 24;
            var v =
                view == "projetar"
                    ? (IPopupView)new ProjectView(s, null)
                    : Lists.View(view, s, run)
                        ?? (
                            view == "ocultos" ? new HiddenView(HiddenTests.With(Samples(), run), () => null, null, null)
                            : view.StartsWith("calendario") ? (IPopupView)CalendarTests.At(view)
                            : new PanelView(s, () => null, new PanelLinks(), null)
                        );
            var size = new Size((int)(v.Size.Width * em) + 2 * m, (int)(v.Size.Height * em) + 2 * m);
            using (var back = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppRgb))
            using (var kit = new PaintKit(look))
            {
                using (var i = Image.FromFile(wall))
                using (var g = Graphics.FromImage(back))
                    g.DrawImage(
                        i,
                        new Rectangle(Point.Empty, size),
                        new Rectangle((int)(i.Width * .5), (int)(i.Height * .2), size.Width, size.Height),
                        GraphicsUnit.Pixel
                    );
                var d = back.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                var px = new int[size.Width * size.Height];
                Marshal.Copy(d.Scan0, px, 0, px.Length);
                back.UnlockBits(d);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var sheet = new GlassSheet(
                    px,
                    size,
                    new Rectangle(Point.Empty, size),
                    new[] { new Rectangle(m, m, size.Width - 2 * m, size.Height - 2 * m) },
                    2 * em,
                    look,
                    1,
                    look.Lift
                );
                long made = watch.ElapsedMilliseconds;
                using (var front = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
                {
                    watch.Restart();
                    d = front.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                    sheet.Compose(d.Scan0, new PointF(120, 90), 1, -.125);
                    front.UnlockBits(d);
                    using (var p = new Painter(Graphics.FromImage(front), kit, em))
                        foreach (var w in v.Build(em, new PointF(m, m)))
                        {
                            using (var off = new Bitmap(1, 1))
                            using (var q = new Painter(Graphics.FromImage(off), kit, em))
                                w.Paint(q, 1000, 1);
                            w.Paint(p, 3000, 1);
                        } // já assentado
                    Console.WriteLine(Path.GetFileName(output) + ": vidro " + made + " ms, quadro " + watch.ElapsedMilliseconds + " ms");
                    using (var g = Graphics.FromImage(back))
                        g.DrawImageUnscaled(front, 0, 0);
                }
                back.Save(output, ImageFormat.Png);
            }
        }
    }
}
