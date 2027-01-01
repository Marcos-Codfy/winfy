using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Winfy.Tray.Presentation
{
    /// <summary>Redimensiona a imagem do painel enquanto ele abre e fecha. Em inteiros, porque roda a cada quadro.</summary>
    sealed class Stretch
    {
        readonly int width,
            height;
        readonly int[] from,
            to;

        public Stretch(Size size)
        {
            width = size.Width;
            height = size.Height;
            from = new int[width * height];
            to = new int[width * height];
        }

        public bool Fits(Size size)
        {
            return size.Width == width && size.Height == height;
        }

        /// <summary>Troca a imagem por ela mesma encolhida em (left, top), com o resto transparente.</summary>
        public void Apply(IntPtr bits, double left, double top, double sx, double sy)
        {
            Marshal.Copy(bits, from, 0, from.Length);
            Shrink(left, top, sx, sy);
            Marshal.Copy(to, 0, bits, to.Length);
        }

        void Shrink(double left, double top, double sx, double sy)
        {
            int stepX = (int)(65536 / sx),
                stepY = (int)(65536 / sy);
            Parallel.For(0, height, y =>
            {
                int row = y * width;
                long v = (long)((y + .5 - top) / sy * 65536) - 32768;
                Array.Clear(to, row, width);
                if (v < 0 || v >= (long)(height - 1) << 16)
                    return;
                int y0 = (int)(v >> 16) * width,
                    fy = (int)(v >> 8 & 255);
                long u = (long)((.5 - left) / sx * 65536) - 32768;
                for (int x = 0; x < width; x++, u += stepX)
                {
                    if (u < 0 || u >= (long)(width - 1) << 16)
                        continue;
                    int i = y0 + (int)(u >> 16),
                        fx = (int)(u >> 8 & 255);
                    to[row + x] = Blend(Blend(from[i], from[i + 1], fx), Blend(from[i + width], from[i + width + 1], fx), fy);
                }
            });
        }

        // Mistura os quatro canais de uma vez, dois a dois.
        static int Blend(int a, int b, int f)
        {
            uint x = (uint)a,
                y = (uint)b,
                g = (uint)f,
                k = 256 - g;
            return (int)(
                ((x & 0xFF00FF) * k + (y & 0xFF00FF) * g >> 8 & 0xFF00FF) | ((x >> 8 & 0xFF00FF) * k + (y >> 8 & 0xFF00FF) * g & 0xFF00FF00)
            );
        }
    }
}
