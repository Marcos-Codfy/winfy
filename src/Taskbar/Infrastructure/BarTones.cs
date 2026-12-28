using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Lê na tela a cor que a barra tem perto das pontas de cada ilha, para a borda combinar em qualquer modo e fundo.</summary>
    static class BarTones
    {
        const int Wide = 3,
            High = 9,
            Points = Wide * High;

        /// <param name="tones">Cores anteriores, esquerda e direita de cada ilha. Voltam iguais quando não dá para ler.</param>
        /// <param name="onTop">Diz se a ilha está à vista: sem isso, a cor lida seria a de outra janela.</param>
        public static Color[] Read(Rectangle[] islands, Color[] tones, Point origin, float scale, Func<Rectangle, bool> onTop)
        {
            if (islands.Length == 0)
                return new Color[0];
            bool first = tones.Length != islands.Length * 2;
            var fresh = first ? new Color[islands.Length * 2] : (Color[])tones.Clone();
            int line = Math.Max(1, (int)Math.Round(scale));
            using (var spot = new Bitmap(Wide, High, PixelFormat.Format32bppRgb))
            using (var g = Graphics.FromImage(spot))
                for (int i = 0; i < fresh.Length; i++)
                {
                    var r = islands[i / 2];
                    if (!onTop(r))
                    {
                        if (first)
                            return tones;
                        continue;
                    }
                    int x = i % 2 == 0 ? r.Left + line + 1 : r.Right - line - 4;
                    try
                    {
                        g.CopyFromScreen(origin.X + x, origin.Y + r.Top + r.Height / 2 - 4, 0, 0, spot.Size);
                    }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        return tones;
                    } // tela bloqueada
                    var tone = Average(spot);
                    if (first || Distance(tone, fresh[i]) > 5)
                        fresh[i] = tone;
                }
            return fresh;
        }

        static Color Average(Bitmap spot)
        {
            int red = 0,
                green = 0,
                blue = 0;
            for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                var c = spot.GetPixel(x, y);
                red += c.R;
                green += c.G;
                blue += c.B;
            }
            return Color.FromArgb(red / Points, green / Points, blue / Points);
        }

        static int Distance(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
        }
    }
}
