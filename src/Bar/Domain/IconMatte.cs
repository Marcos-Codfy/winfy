using System;
using System.Drawing;

namespace Winfy.Bar.Domain
{
    /// <summary>
    /// Separa os ícones do fundo liso da barra de tarefas. O resultado já sai multiplicado pela transparência,
    /// pronto para ser desenhado sobre o vidro com a cor cheia.
    /// </summary>
    static class IconMatte
    {
        const int Noise = 5; // granulado do acrílico do Windows
        const double Film = .14,
            Solid = .4; // até Film é película (botão em destaque); a partir de Solid, é ícone

        /// <summary>Cor mais comum em cada canal: a do fundo, que ocupa a maior parte de cada ilha. O vão entre elas vem preto e não conta.</summary>
        public static int Ground(int[] shot, int stride, Rectangle[] areas)
        {
            var bins = new[] { new int[256], new int[256], new int[256] };
            foreach (var area in areas)
                for (int y = area.Top; y < area.Bottom; y++)
                for (int x = area.Left; x < area.Right; x++)
                {
                    int c = shot[y * stride + x];
                    bins[0][c >> 16 & 255]++;
                    bins[1][c >> 8 & 255]++;
                    bins[2][c & 255]++;
                }
            int color = 0;
            foreach (var b in bins)
            {
                int best = 0,
                    most = -1;
                for (int i = 0; i < 256; i++)
                {
                    int n = 0;
                    for (int j = Math.Max(0, i - 2); j <= Math.Min(255, i + 2); j++)
                        n += b[j];
                    if (n > most)
                    {
                        most = n;
                        best = i;
                    }
                }
                color = color << 8 | best;
            }
            return color;
        }

        public static int Pixel(int c, int ground)
        {
            double m = 0;
            bool same = true;
            for (int s = 0; s <= 16; s += 8)
            {
                int v = c >> s & 255,
                    g = ground >> s & 255,
                    d = v - g;
                if (Math.Abs(d) <= Noise)
                    continue;
                same = false;
                double part = d > 0 ? d / (255.0 - g) : -d / (double)g;
                if (g > 190 && d > 0 || g < 65 && d < 0 && v > g / 2)
                    part = Math.Min(part, Film); // perto do limite do canal, a conta exagera
                m = Math.Max(m, part);
            }
            if (same)
                return 0;
            double a = m <= Film ? m : Math.Min(1, Film + (m - Film) * (1 - Film) / (Solid - Film));
            int alpha = (int)Math.Round(a * 255),
                result = alpha << 24;
            for (int s = 0; s <= 16; s += 8)
                result |= Math.Max(0, Math.Min(alpha, (int)Math.Round((c >> s & 255) - (1 - a) * (ground >> s & 255)))) << s;
            return result;
        }

        /// <summary>Recorta as áreas indicadas; o resto fica transparente. Devolve falso se nada mudou.</summary>
        /// <param name="areas">Da esquerda para a direita, sem uma cobrir a outra.</param>
        public static bool Cut(int[] shot, int stride, Rectangle[] areas, int[] into)
        {
            int ground = Ground(shot, stride, areas);
            bool changed = false;
            for (int row = 0; row < into.Length; row += stride)
            {
                int y = row / stride,
                    x = 0;
                foreach (var area in areas)
                {
                    if (y < area.Top || y >= area.Bottom)
                        continue;
                    for (; x < area.Left; x++)
                        changed |= Put(into, row + x, 0);
                    for (; x < area.Right; x++)
                        changed |= Put(into, row + x, Pixel(shot[row + x], ground));
                }
                for (; x < stride; x++)
                    changed |= Put(into, row + x, 0);
            }
            return changed;
        }

        static bool Put(int[] into, int at, int value)
        {
            if (into[at] == value)
                return false;
            into[at] = value;
            return true;
        }

        /// <summary>Colunas do ícone mais próximo de um ponto, ou vazio se não há nenhum a menos de "reach".</summary>
        /// <param name="gap">Colunas vazias que separam um ícone do outro. Vãos menores fazem parte do desenho.</param>
        public static Rectangle Nearest(int[] icons, int stride, Rectangle area, int near, int gap, int reach)
        {
            Rectangle best = Rectangle.Empty;
            int from = -1,
                last = -1;
            for (int x = area.Left; x <= area.Right; x++)
            {
                bool solid = false;
                for (int y = area.Top; x < area.Right && y < area.Bottom && !solid; y++)
                    solid = (uint)icons[y * stride + x] >> 24 > 100;
                if (solid)
                {
                    if (from < 0)
                        from = x;
                    last = x;
                    continue;
                }
                if (from < 0 || x < area.Right && x - last < gap)
                    continue;
                int off = Math.Abs((from + last) / 2 - near);
                if (off < reach)
                {
                    reach = off;
                    best = Rectangle.FromLTRB(from, area.Top, last + 1, area.Bottom);
                }
                from = -1;
            }
            return best;
        }

        /// <summary>Soma um ponto recortado por cima de outro, os dois já multiplicados.</summary>
        public static int Over(int under, int top)
        {
            uint a = (uint)top >> 24;
            if (a == 0)
                return under;
            if (a == 255)
                return top;
            uint keep = 256 - a,
                u = (uint)under;
            return (int)((uint)top + ((u & 0xFF00FF) * keep >> 8 & 0xFF00FF) + ((u >> 8 & 0xFF00FF) * keep & 0xFF00FF00));
        }
    }
}
