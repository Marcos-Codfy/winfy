using System;
using System.Threading.Tasks;

namespace Winfy.Tray.Domain
{
    /// <summary>Desfoque do vidro: três médias móveis em cada sentido, parecidas com um desfoque gaussiano.</summary>
    static class SoftFocus
    {
        public static void Apply(int[] image, int width, int height, int radius)
        {
            if (radius <= 0)
                return;
            var spare = new int[image.Length];
            for (int i = 0; i < 3; i++)
            {
                Pass(image, spare, width, height, radius); // cada passada devolve a imagem virada
                Pass(spare, image, height, width, radius);
            }
        }

        // Média móvel na horizontal, devolvendo a imagem deitada: duas passadas desfocam nos dois sentidos.
        static void Pass(int[] a, int[] o, int w, int h, int r)
        {
            int n = 2 * r + 1;
            var part = new byte[n * 256];
            for (int i = 0; i < part.Length; i++)
                part[i] = (byte)(i / n); // tabela no lugar de três divisões por ponto
            // Em faixas de 16 linhas: como a saída é deitada, linhas vizinhas dividem a mesma linha de cache e os núcleos se atrapalhariam.
            Parallel.For(0, (h + 15) / 16, band =>
            {
                for (int y = band * 16; y < Math.Min(h, band * 16 + 16); y++)
                {
                    int row = y * w,
                        red = 0,
                        green = 0,
                        blue = 0;
                    for (int x = -r; x <= r; x++)
                    {
                        int c = a[row + Math.Max(0, Math.Min(w - 1, x))];
                        red += c >> 16 & 255;
                        green += c >> 8 & 255;
                        blue += c & 255;
                    }
                    for (int x = 0; x < w; x++)
                    {
                        o[x * h + y] = part[red] << 16 | part[green] << 8 | part[blue];
                        int add = a[row + Math.Min(w - 1, x + r + 1)],
                            cut = a[row + Math.Max(0, x - r)];
                        red += (add >> 16 & 255) - (cut >> 16 & 255);
                        green += (add >> 8 & 255) - (cut >> 8 & 255);
                        blue += (add & 255) - (cut & 255);
                    }
                }
            });
        }
    }
}
