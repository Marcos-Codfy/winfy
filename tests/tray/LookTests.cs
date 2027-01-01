using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Tray.Tests
{
    /// <summary>Os três desenhos de ícone precisam ser diferentes de verdade, e o vidro não pode quebrar com a tela trocada.</summary>
    static class LookTests
    {
        const int Size = 48;

        /// <param name="file">Aparência gerada pela página, com os ícones de verdade.</param>
        public static void Run(Action<string, bool> check, string file)
        {
            Icons(check, file);
            Glass(check);
            var old = string.Join("\n", file.Split('\n').Where(l => !l.StartsWith("glow=")));
            check("aparência gravada por versão antiga continua valendo", TrayLookFile.Read(old).Glow == 0xFFFFFF);
        }

        static void Icons(Action<string, bool> check, string file)
        {
            foreach (string name in new[] { "wifi", "sound", "battery", "chevron", "bell", "cog" })
            {
                int[] line = Draw(file, name, "linha"),
                    solid = Draw(file, name, "cheio"),
                    duo = Draw(file, name, "duplo");
                check(name + ": Cheio tem mais tinta que Linha", Ink(solid) > Ink(line) * 1.2);
                check(name + ": Dois tons tem mais tinta que Linha", Ink(duo) > Ink(line) * 1.1);
                check(name + ": Cheio e Dois tons são diferentes", Apart(solid, duo) > .15);
            }
            int[] low = Draw(file, "battery", "cheio", 15),
                high = Draw(file, "battery", "cheio", 90);
            check("bateria cheia: o nível aparece", Ink(high) > Ink(low) * 1.3);
        }

        static double Ink(int[] pixels)
        {
            return pixels.Sum(p => (p >> 24 & 255) / 255.0);
        }

        // Parte do desenho que muda de um para o outro, de 0 a 1.
        static double Apart(int[] a, int[] b)
        {
            return a.Zip(b, (x, y) => Math.Abs((x >> 24 & 255) - (y >> 24 & 255)) / 255.0).Sum() / Math.Max(Ink(a), Ink(b));
        }

        static int[] Draw(string file, string name, string style, int battery = 60)
        {
            var look = TrayLookFile.Read(string.Join("\n", file.Split('\n').Select(l => l.StartsWith("icons=") ? "icons=" + style : l)));
            using (var kit = new PaintKit(look))
            using (var image = new Bitmap(Size * 2, Size, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(image))
                    new Painter(g, kit, 12).Icon(
                        name,
                        new RectangleF(0, 0, Size * 2, Size),
                        0xFFFFFF,
                        0x120924,
                        r => r == "mute" ? 0 : 1,
                        true,
                        -1,
                        battery,
                        false
                    );
                var d = image.LockBits(new Rectangle(0, 0, Size * 2, Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                var pixels = new int[Size * 2 * Size];
                Marshal.Copy(d.Scan0, pixels, 0, pixels.Length);
                image.UnlockBits(d);
                return pixels;
            }
        }

        static void Glass(Action<string, bool> check)
        {
            var size = new Size(60, 40);
            var pane = new[] { new Rectangle(8, 8, 44, 24) };
            foreach (
                var valid in new[]
                {
                    Rectangle.Empty,
                    new Rectangle(500, 500, 60, 40), // a janela foi para o outro monitor
                    new Rectangle(-30, 0, 60, 40),
                    new Rectangle(59, 0, 1, 40),
                    new Rectangle(0, 0, 900, 900),
                }
            )
            {
                string error = "";
                try
                {
                    new GlassSheet(new int[60 * 40], size, valid, pane, 12, new TrayLook(), 1, 0);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                check("vidro aguenta o trecho lido " + valid + " " + error, error == "");
            }
        }
    }
}
