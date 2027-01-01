using System;
using System.Globalization;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Lê o arquivo que o Winfy grava ao aplicar: uma opção por linha, "nome=valor".</summary>
    static class TrayLookFile
    {
        public static TrayLook Read(string text)
        {
            var v = text.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Contains("="))
                .ToDictionary(l => l.Substring(0, l.IndexOf('=')), l => l.Substring(l.IndexOf('=') + 1));
            var look = new TrayLook
            {
                Tint = Color(v["tint"]),
                Ink = Color(v["ink"]),
                OnInk = Color(v["onink"]),
                Alpha = Number(v["alpha"]),
                Blur = Number(v["blur"]),
                Lens = Number(v["lens"]),
                Split = Number(v["split"]),
                Lift = Number(v["lift"]),
                Tones = v["tones"].Split(',').Select(Color).ToArray(),
                On = v["on"].Split(',').Select(Color).ToArray(),
                Rim = v["rim"].Split(',').Select(c => uint.Parse(c, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray(),
                RimWidth = Number(v["rimwidth"]),
                Drops = v["layout"] == "gotas",
                Protect = v["protect"] == "1",
                Fill =
                    v["icons"] == "linha" ? IconFill.Line
                    : v["icons"] == "cheio" ? IconFill.Solid
                    : IconFill.Duo,
            };
            string light;
            look.Light = v.TryGetValue("light", out light) ? light == "1" : Contrast.Luminance(look.Ink) < .2; // arquivos antigos não têm a linha
            string glow;
            if (v.TryGetValue("glow", out glow))
            {
                var g = glow.Split('|');
                look.Glow = Color(g[0]);
                look.GlowWidth = Number(g[1]);
                look.GlowForce = Number(g[2]);
            }
            if (look.Tones.Length != 4 || look.On.Length != 4)
                throw new FormatException("A bandeja precisa de quatro tons.");
            foreach (var p in v.Where(p => p.Key.StartsWith("icon.")))
            {
                var f = p.Value.Split('|');
                look.Icons[p.Key.Substring(5)] = new IconArt(
                    p.Key.Substring(5),
                    int.Parse(f[0]),
                    Number(f[1]),
                    f.Skip(2).Select(x => x.Split(',')).Select(x => new IconPart(x[0][0], x[1], x[2])).ToArray()
                );
            }
            return look;
        }

        static int Color(string hex)
        {
            return int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        static double Number(string s)
        {
            return double.Parse(s, CultureInfo.InvariantCulture);
        }
    }
}
