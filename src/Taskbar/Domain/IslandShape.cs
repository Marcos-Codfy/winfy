using System;
using System.Drawing;

namespace Winfy.Taskbar.Domain
{
    /// <summary>
    /// Forma das ilhas: curva contínua nos cantos, com a cobertura de cada pixel calculada em 64 pontos.
    /// O recorte do Windows só sabe mostrar ou esconder um pixel inteiro; os parciais são pintados à parte.
    /// </summary>
    sealed class IslandShape
    {
        const double Power = 2.5; // 2 seria um arco de círculo; acima disso a curva entra mais suave na reta
        readonly int corner,
            spread;
        readonly double[,] outer,
            inner; // cobertura no canto superior esquerdo: forma inteira e forma sem o filete

        public readonly float Scale;
        public int Spread
        {
            get { return spread; }
        }

        public IslandShape(float scale)
        {
            Scale = scale;
            corner = (int)Math.Round(20 * scale);
            spread = (int)Math.Round(6 * scale);
            double line = Math.Max(1, Math.Round(scale));
            outer = Corner(0);
            inner = Corner(line);
        }

        double[,] Corner(double inset)
        {
            var c = new double[corner, corner];
            double size = corner - inset;
            for (int y = 0; y < corner; y++)
            for (int x = 0; x < corner; x++)
            {
                int hits = 0;
                for (int i = 0; i < 64; i++)
                {
                    double u = (corner - x - (i % 8 + .5) / 8) / size,
                        v = (corner - y - (i / 8 + .5) / 8) / size;
                    if (u <= 1 && v <= 1 && Math.Pow(u, Power) + Math.Pow(v, Power) <= 1)
                        hits++;
                }
                c[y, x] = hits / 64.0;
            }
            return c;
        }

        double Cover(double[,] table, Rectangle r, int x, int y)
        {
            if (!r.Contains(x, y))
                return 0;
            return table[
                Math.Min(Math.Min(y - r.Top, r.Bottom - 1 - y), corner - 1),
                Math.Min(Math.Min(x - r.Left, r.Right - 1 - x), corner - 1)
            ];
        }

        /// <summary>Quantos pixels a linha recua até o primeiro totalmente cheio.</summary>
        public int Indent(Rectangle r, int y)
        {
            int row = Math.Min(Math.Min(y - r.Top, r.Bottom - 1 - y), corner - 1),
                x = 0;
            while (x < corner - 1 && outer[row, x] < 1)
                x++;
            return x;
        }

        /// <summary>
        /// Pinta uma ilha em duas imagens: "inside" cobre a barra (filete de luz) e "outside" fica em volta dela
        /// (pixels parciais da curva e sombra). "top" é quanto a imagem de fora começa acima da barra.
        /// </summary>
        public void Draw(
            Rectangle r,
            int[] inside,
            int[] outside,
            int width,
            int height,
            int top,
            Color left,
            Color right,
            double opacity,
            bool light
        )
        {
            double radius = corner * .8;
            for (int y = Math.Max(-top, r.Top - spread); y < Math.Min(height, r.Bottom + spread); y++)
            for (int x = Math.Max(0, r.Left - spread); x < Math.Min(width, r.Right + spread); x++)
            {
                double full = Cover(outer, r, x, y),
                    rim = full - Cover(inner, r, x, y);
                double down = Math.Max(0, Math.Min(1, (y - r.Top) / (double)r.Height));
                double shine = light ? .12 + .10 * down : .34 - .22 * down; // a luz vem de cima
                int ink = light ? 0x120924 : 0xFFFFFF;
                if (full >= 1)
                {
                    // A barra translúcida também enfraquece o que está dentro dela: compensa para o filete ficar igual por fora.
                    if (rim > 0)
                        inside[y * width + x] = Pixel(ink, Math.Min(1, shine / opacity) * rim);
                    continue;
                }
                double dx = Math.Max(0, Math.Abs(x + .5 - (r.Left + r.Width / 2.0)) - (r.Width / 2.0 - radius)),
                    dy = Math.Max(0, Math.Abs(y - .5 - (r.Top + r.Height / 2.0)) - (r.Height / 2.0 - radius));
                double far = Math.Max(0, Math.Min(1, (Math.Sqrt(dx * dx + dy * dy) - radius) / spread)),
                    shadow = (light ? .12 : .26) * (1 - far) * (1 - far);
                Color fill = x < r.Left + r.Width / 2 ? left : right;
                double lit = full > 0 ? shine * rim / full : 0,
                    alpha = full + shadow * (1 - full);
                if (alpha < .004)
                    continue;
                // A cor já sai multiplicada pela transparência, como o Windows espera.
                int red = (int)Math.Round((fill.R + ((ink >> 16 & 255) - fill.R) * lit) * full),
                    green = (int)Math.Round((fill.G + ((ink >> 8 & 255) - fill.G) * lit) * full),
                    blue = (int)Math.Round((fill.B + ((ink & 255) - fill.B) * lit) * full);
                outside[(y + top) * width + x] = (int)Math.Round(alpha * 255) << 24 | red << 16 | green << 8 | blue;
            }
        }

        static int Pixel(int rgb, double alpha)
        {
            return (int)Math.Round(alpha * 255) << 24
                | (int)Math.Round((rgb >> 16 & 255) * alpha) << 16
                | (int)Math.Round((rgb >> 8 & 255) * alpha) << 8
                | (int)Math.Round((rgb & 255) * alpha);
        }
    }
}
