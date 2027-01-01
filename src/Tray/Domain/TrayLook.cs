using System.Collections.Generic;

namespace Winfy.Tray.Domain
{
    /// <summary>Parte de um ícone: o tipo (veja IconStyle; "l" é só traço) e o papel dela na animação.</summary>
    sealed class IconPart
    {
        public readonly char Kind;
        public readonly string Role,
            Path;

        public IconPart(char kind, string role, string path)
        {
            Kind = kind;
            Role = role;
            Path = path;
        }
    }

    sealed class IconArt
    {
        public readonly string Name;
        public readonly int Tone;
        public readonly double Width;
        public readonly IconPart[] Parts;

        public IconArt(string name, int tone, double width, IconPart[] parts)
        {
            Name = name;
            Tone = tone;
            Width = width;
            Parts = parts;
        }
    }

    enum IconFill
    {
        Line,
        Solid,
        Duo,
    }

    /// <summary>Aparência escolhida: material do vidro, cores e desenhos. Cores em 0xRRGGBB.</summary>
    sealed class TrayLook
    {
        public int Tint,
            Ink = 0xFFFFFF,
            OnInk = 0x120924;
        public double Alpha = .34,
            Blur = 1.5,
            Lens = 26,
            Split,
            Lift = .1;
        public int[] Tones =  { 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF },
            On =  { 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF };
        public uint[] Rim = { 0xD9FFFFFF, 0x26FFFFFF, 0x80FFFFFF, 0x26FFFFFF, 0xD9FFFFFF }; // cores em volta da borda, 0xAARRGGBB
        public double RimWidth = 1,
            GlowWidth = 3.2,
            GlowForce = .26;
        public int Glow = 0xFFFFFF; // luz por dentro da borda
        public bool Drops,
            Protect = true;
        public IconFill Fill = IconFill.Duo;
        public Dictionary<string, IconArt> Icons = new Dictionary<string, IconArt>();
        public bool Light; // vidro claro com texto escuro
    }
}
