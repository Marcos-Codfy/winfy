using System;
using System.Collections.Generic;
using System.Linq;

namespace Winfy.Theme.Domain
{
    /// <summary>Cor de destaque em 7 tons, do mais claro ao mais escuro, nos formatos que o Windows usa.</summary>
    sealed class AccentPalette
    {
        const int Tones = 7,
            Main = 3,
            Dark = 4;
        readonly int[] rgb;

        /// <param name="colors">Tons em #RRGGBB.</param>
        public AccentPalette(string[] colors)
        {
            if (colors == null || colors.Length != Tones)
                throw new ArgumentException("Paleta de destaque inválida.");
            rgb = colors.Select(Parse).ToArray();
        }

        /// <summary>Cor de destaque e tom do menu, com vermelho e azul trocados, como o Windows guarda.</summary>
        public int Accent
        {
            get { return Abgr(rgb[Main]); }
        }
        public int StartMenu
        {
            get { return Abgr(rgb[Dark]); }
        }

        /// <summary>Cor das bordas das janelas.</summary>
        public int Border
        {
            get { return unchecked((int)0xC4000000) | rgb[Main]; }
        }

        /// <summary>Os 7 tons e a cor complementar fixa do Windows, 4 bytes cada.</summary>
        public byte[] Bytes
        {
            get
            {
                var bytes = new List<byte>();
                foreach (int c in rgb)
                    bytes.AddRange(new byte[] { (byte)(c >> 16), (byte)(c >> 8), (byte)c, 0 });
                bytes.AddRange(new byte[] { 0x88, 0x17, 0x98, 0 });
                return bytes.ToArray();
            }
        }

        static int Parse(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
                throw new ArgumentException("Cor inválida: " + hex);
            try
            {
                return Convert.ToInt32(hex.Substring(1), 16);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Cor inválida: " + hex);
            }
        }

        static int Abgr(int c)
        {
            return unchecked((int)0xFF000000) | (c & 0xFF) << 16 | c & 0xFF00 | c >> 16 & 0xFF;
        }
    }
}
