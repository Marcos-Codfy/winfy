using System;
using System.Collections.Generic;

namespace Winfy.Tray.Domain
{
    /// <summary>Conta de contraste da WCAG e a película mínima para o texto continuar legível sobre o vidro.</summary>
    static class Contrast
    {
        const double Text = 5.0,
            Icon = 3.3; // um pouco acima de 4,5 e 3, de folga
        static readonly double[] Linear = BuildLinear();

        static double[] BuildLinear()
        {
            var t = new double[256];
            for (int i = 0; i < 256; i++)
            {
                double v = i / 255.0;
                t[i] = v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
            }
            return t;
        }

        public static double Luminance(int rgb)
        {
            return .2126 * Linear[rgb >> 16 & 255] + .7152 * Linear[rgb >> 8 & 255] + .0722 * Linear[rgb & 255];
        }

        public static double Ratio(int a, int b)
        {
            double x = Luminance(a),
                y = Luminance(b);
            return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
        }

        public static int Mix(int under, int over, double alpha)
        {
            // Conta em inteiros: roda uma vez por ponto do vidro.
            int a = (int)(alpha * 65536),
                b = 65536 - a,
                half = 32768;
            int red = ((under >> 16 & 255) * b + (over >> 16 & 255) * a + half) >> 16,
                green = ((under >> 8 & 255) * b + (over >> 8 & 255) * a + half) >> 16,
                blue = ((under & 255) * b + (over & 255) * a + half) >> 16;
            return red << 16 | green << 8 | blue;
        }

        /// <summary>Pior contraste de uma cor sobre os pontos do fundo, com a película e a camada dos botões por cima.</summary>
        public static double Worst(IEnumerable<int> behind, int tint, double alpha, double lift, int color)
        {
            double worst = 21;
            foreach (int p in behind)
                worst = Math.Min(worst, Ratio(color, Mix(Mix(p, tint, alpha), 0xFFFFFF, lift)));
            return worst;
        }

        // Igual a Worst >= least, mas para no primeiro ponto ruim.
        static bool Reads(IEnumerable<int> behind, int tint, double alpha, double lift, int color, double least)
        {
            foreach (int p in behind)
                if (Ratio(color, Mix(Mix(p, tint, alpha), 0xFFFFFF, lift)) < least)
                    return false;
            return true;
        }

        /// <summary>Menor película que mantém texto e ícones legíveis: nunca abaixo da escolhida nem acima de 0,96.</summary>
        public static double SafeAlpha(ICollection<int> behind, TrayLook look, double lift)
        {
            if (!look.Protect)
                return look.Alpha;
            for (double a = look.Alpha; a < .96; a += .02)
            {
                bool ok = Reads(behind, look.Tint, a, lift, look.Ink, Text);
                for (int i = 0; ok && i < look.Tones.Length; i++)
                    ok = Reads(behind, look.Tint, a, lift, look.Tones[i], Icon);
                if (ok)
                    return a;
            }
            return .96;
        }

        /// <summary>Tira cores quase iguais, para a conta ficar leve.</summary>
        public static ICollection<int> Distinct(int[] pixels)
        {
            var seen = new bool[32768];
            var list = new List<int>();
            foreach (int p in pixels)
            {
                int key = p >> 9 & 0x7C00 | p >> 6 & 0x3E0 | p >> 3 & 0x1F;
                if (seen[key])
                    continue;
                seen[key] = true;
                list.Add(p & 0xFFFFFF);
            }
            return list;
        }
    }
}
