namespace Winfy.Tray.Domain
{
    /// <summary>
    /// O que muda entre os três desenhos. Linha: traço fino, sem miolo. Cheio: formas sólidas e traço grosso. Dois tons: traço com um
    /// miolo mais claro da mesma cor. Os mesmos números estão em tray.css, para a prévia ser igual.
    /// </summary>
    static class IconStyle
    {
        public const char Shape = 'a', // pode ser preenchida
            Detail = 'i', // por dentro de uma forma
            Shade = 'f', // sombra que só existe em Dois tons
            Vessel = 'r'; // recipiente, como o corpo da bateria

        /// <summary>Grossura do traço na grade de 24; zero não desenha.</summary>
        public static float Stroke(IconFill fill, char kind)
        {
            if (kind == Shade || kind == Vessel && fill == IconFill.Solid)
                return 0;
            return fill == IconFill.Line ? 1.5f
                : fill == IconFill.Solid && kind != Shape && kind != Detail ? 2.8f
                : 2;
        }

        /// <summary>Transparência do miolo; zero não pinta.</summary>
        public static double Fill(IconFill fill, char kind)
        {
            if (kind == Shape)
                return fill == IconFill.Solid ? 1
                    : fill == IconFill.Duo ? .42
                    : 0;
            if (kind == Shade || kind == Vessel)
                return fill == IconFill.Duo ? .3
                    : fill == IconFill.Solid && kind == Vessel ? .4
                    : 0;
            return 0;
        }
    }
}
