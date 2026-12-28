using System;
using System.Collections.Generic;
using System.Linq;

namespace Winfy.Theme.Domain
{
    /// <summary>Cores do tema para janelas de texto, em 0xRRGGBB.</summary>
    static class TerminalScheme
    {
        public const string Name = "Codfy";
        public const int Background = 0x120924,
            Foreground = 0xF4F3EF,
            Cursor = 0xFF6B00,
            Selection = 0x7B2CBF;

        /// <summary>As 16 cores na ordem do padrão ANSI: preto, vermelho, verde, amarelo, azul, roxo, ciano e branco; depois, as claras.</summary>
        public static readonly int[] Ansi =
        {
            0x1B0D36,
            0xFF4D6D,
            0x7BD88F,
            0xFFB057,
            0x6C8CFF,
            0xB07BE6,
            0x00C9AE,
            0xD9D4E3,
            0x8A7FA3,
            0xFF7A92,
            0xA9F0B8,
            0xCCFF00,
            0x93AAFF,
            0xCFA5F7,
            0x00F5D4,
            0xFFFFFF,
        };

        /// <summary>
        /// Valores do console clássico, a janela do CMD fora do Terminal. A ordem das cores é outra (azul antes do vermelho),
        /// cada cor vem como 0xBBGGRR, e texto e fundo são posições da própria tabela.
        /// </summary>
        public static Dictionary<string, int> Console()
        {
            var table = Enumerable.Range(0, 16).Select(i => Ansi[i & 8 | (i & 1) << 2 | i & 2 | (i & 4) >> 2]).ToArray();
            table[0] = Background;
            table[7] = Foreground;
            var values = new Dictionary<string, int>();
            for (int i = 0; i < 16; i++)
                values["ColorTable" + i.ToString("00")] = Reverse(table[i]);
            values["ScreenColors"] = 0x07; // fundo na posição 0, texto na 7
            values["PopupColors"] = 0x70;
            values["CursorColor"] = Reverse(Cursor);
            return values;
        }

        static int Reverse(int rgb)
        {
            return (rgb & 255) << 16 | rgb & 0xFF00 | rgb >> 16 & 255;
        }
    }
}
