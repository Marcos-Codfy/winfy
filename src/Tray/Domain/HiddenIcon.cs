namespace Winfy.Tray.Domain
{
    /// <summary>Ícone de programa que o Windows guarda atrás da setinha.</summary>
    sealed class HiddenIcon
    {
        public string Name = "";

        /// <summary>Posição entre os de mesmo nome, porque dois programas podem usar o mesmo texto.</summary>
        public int Twin;

        /// <summary>Lugar na lista do Windows e tamanho dela.</summary>
        public int Order,
            Among;
        public int Size;
        public int[] Pixels = new int[0]; // 0xAARRGGBB, sem multiplicar pela transparência

        /// <summary>De uma cor só: pode receber a cor do tema. Os coloridos ficam como são.</summary>
        public bool Plain;

        public bool Same(HiddenIcon o)
        {
            return Name == o.Name
                && Twin == o.Twin
                && Size == o.Size
                && Plain == o.Plain
                && System.Linq.Enumerable.SequenceEqual(Pixels, o.Pixels);
        }
    }

    /// <summary>Separa o desenho do fundo liso em que o Windows o mostra.</summary>
    static class IconCutout
    {
        public static HiddenIcon From(string name, int twin, int size, int[] shot)
        {
            int back = Backdrop(shot),
                strongest = 0,
                colored = 0,
                seen = 0;
            var pixels = new int[shot.Length];
            for (int i = 0; i < shot.Length; i++)
            {
                // A menor transparência que explica a cor vista: recompor sobre o mesmo fundo dá o ponto original.
                double alpha = 0;
                for (int s = 16; s >= 0; s -= 8)
                {
                    double c = shot[i] >> s & 255,
                        b = back >> s & 255;
                    alpha = System.Math.Max(
                        alpha,
                        c > b ? (c - b) / (255 - b)
                            : b > 0 ? (b - c) / b
                            : 0
                    );
                }
                if (alpha < .1)
                    continue; // granulado do fundo
                int color = 0,
                    high = 0,
                    low = 255;
                for (int s = 16; s >= 0; s -= 8)
                {
                    double b = back >> s & 255;
                    int v = (int)System.Math.Max(0, System.Math.Min(255, System.Math.Round(b + ((shot[i] >> s & 255) - b) / alpha)));
                    color |= v << s;
                    high = System.Math.Max(high, v);
                    low = System.Math.Min(low, v);
                }
                int a = (int)System.Math.Round(alpha * 255);
                pixels[i] = a << 24 | color;
                strongest = System.Math.Max(strongest, a);
                if (a > 60)
                {
                    seen++;
                    if (high - low > 48)
                        colored++;
                }
            }
            return new HiddenIcon
            {
                Name = name.Trim(),
                Twin = twin,
                Size = size,
                Pixels = pixels,
                Plain = seen > 0 && colored * 12 < seen,
            };
        }

        // A cor mais comum na beirada é o fundo.
        static int Backdrop(int[] shot)
        {
            int side = (int)System.Math.Round(System.Math.Sqrt(shot.Length));
            var count = new System.Collections.Generic.Dictionary<int, int>();
            int best = shot.Length > 0 ? shot[0] & 0xFFFFFF : 0,
                most = 0;
            for (int i = 0; i < shot.Length; i++)
            {
                int x = i % side,
                    y = i / side;
                if (x > 0 && y > 0 && x < side - 1 && y < side - 1)
                    continue;
                int c = shot[i] & 0xFFFFFF,
                    n;
                count.TryGetValue(c, out n);
                count[c] = ++n;
                if (n > most)
                {
                    most = n;
                    best = c;
                }
            }
            return best;
        }
    }
}
