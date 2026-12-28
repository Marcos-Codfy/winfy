using System;
using System.Drawing;

namespace Winfy.Tray.Presentation
{
    /// <summary>Medidas comuns: quadrados de 4 em, folga de 0,7 e margem de 0,9.</summary>
    static class Grid
    {
        public const float Tile = 4,
            Gap = .7f,
            Edge = .9f,
            Step = Tile + Gap;

        public static T At<T>(T w, float em, PointF corner, float x, float y, float wide, float high, float radius)
            where T : Widget
        {
            w.Box = new RectangleF(corner.X + (Edge + x) * em, corner.Y + (Edge + y) * em, wide * em, high * em);
            w.Radius = radius * em;
            return w;
        }
    }

    /// <summary>Linha de texto no pé do painel: diz o que faz o botão sob o ponteiro.</summary>
    sealed class HintLine : Widget
    {
        public Func<string> Words;

        public override bool Contains(PointF p)
        {
            return false;
        }

        protected override void Draw(Painter p, int now)
        {
            p.Text(Words(), Box, .86f, false, Side.Center, 1);
        }
    }

    /// <summary>Texto fixo de um painel.</summary>
    sealed class Label : Widget
    {
        public string Text;
        public Side Side = Side.Center;
        public float Size = 1;
        public bool Strong,
            Marked;

        public override bool Contains(PointF p)
        {
            return false;
        }

        protected override void Draw(Painter p, int now)
        {
            if (!Marked)
            {
                p.Text(Text, Box, Size, Strong, Side, 1);
                return;
            }
            float d = Math.Min(Box.Width, Box.Height);
            p.Fill(Middle(Box, d, d), d / 2, p.Look.On[1], 1);
            using (var b = new SolidBrush(p.Of(p.Look.OnInk, 1)))
            using (
                var f = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                }
            )
            using (var font = new Font("Segoe UI Semibold", Size * p.Em, FontStyle.Regular, GraphicsUnit.Pixel))
                p.G.DrawString(Text, font, b, Box, f);
        }
    }
}
