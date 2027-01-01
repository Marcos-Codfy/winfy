using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Tray.Tests
{
    /// <summary>Troca do minuto, desenhada quadro a quadro em uma imagem: a hora não pode sumir no meio.</summary>
    static class MotionTests
    {
        const int W = 120,
            H = 24;

        public static void Run(Action<string, bool> check)
        {
            var look = new TrayLook
            {
                Ink = 0xFFFFFF,
                Tones = new int[4],
                On = new int[4],
            };
            using (var kit = new PaintKit(look))
            {
                foreach (var pair in new[] { new[] { "22:55", "22:56" }, new[] { "09:59", "10:00" }, new[] { "POR", "ENG" } })
                    Roll(check, kit, pair[0], pair[1]);
                OnlyWhatChanged(check, kit);
                var line = new RollingText();
                Ink(kit, line, "22:55", 0);
                Ink(kit, line, "22:56", 1000);
                Widget.Still = true;
                Ink(kit, line, "22:57", 2000);
                check("com menos movimento, troca direto", !line.Moving(2000));
                Widget.Still = false;
            }
        }

        static void Roll(Action<string, bool> check, PaintKit kit, string before, string now)
        {
            var line = new RollingText();
            int full = Ink(kit, line, before, 0);
            check(before + ": a primeira vez aparece parada", !line.Moving(0) && full > 0);
            int least = int.MaxValue,
                last = 0,
                end = 0;
            for (int t = 1000; t < 3000 && (t == 1000 || line.Moving(t)); t += 8)
            {
                last = Ink(kit, line, now, t);
                least = Math.Min(least, last);
                end = t;
            }
            check(before + " → " + now + ": sempre há texto na tela " + least + " de " + full, least > full * .45);
            check(before + " → " + now + ": termina sozinho em menos de meio segundo", end - 1000 < 500);
            check(before + " → " + now + ": para no texto certo", Ink(kit, line, now, 5000) == Ink(kit, new RollingText(), now, 0));
        }

        // "1" é mais estreito que "0": ainda assim, só a coluna do último algarismo pode mudar.
        static void OnlyWhatChanged(Action<string, bool> check, PaintKit kit)
        {
            var line = new RollingText();
            var still = Columns(kit, line, "23:20", 0);
            int first = W;
            foreach (int t in new[] { 1000, 1060, 1150, 1300, 5000 })
            {
                var now = Columns(kit, line, "23:21", t);
                first = Math.Min(first, Enumerable.Range(0, W).First(x => t == 1000 && x == W - 1 || now[x] != still[x]));
            }
            int from = Enumerable.Range(0, W).First(x => still[x] > 0),
                to = Enumerable.Range(0, W).Last(x => still[x] > 0);
            check("23:20 para 23:21: só o último algarismo anda " + first, first > from + (to - from) * .7);
        }

        /// <summary>Quanto de texto há na imagem.</summary>
        static int Ink(PaintKit kit, RollingText line, string text, int time)
        {
            return Columns(kit, line, text, time).Sum();
        }

        static int[] Columns(PaintKit kit, RollingText line, string text, int time)
        {
            using (var image = new Bitmap(W, H, PixelFormat.Format32bppPArgb))
            {
                using (var p = new Painter(Graphics.FromImage(image), kit, 12))
                    line.Draw(p, text, new RectangleF(20, 4, 80, 15.4f), 1, true, Side.Right, time);
                var sum = new int[W];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    sum[x] += image.GetPixel(x, y).A;
                return sum;
            }
        }
    }
}
