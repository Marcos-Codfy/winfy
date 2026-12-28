using System;
using System.Drawing;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Texto e andamento dentro da pílula.</summary>
    sealed class StatusLine : Widget
    {
        public string Title = "",
            Detail = "";
        public double Ratio = -1;
        Glide shown = new Glide(0);

        public override bool Contains(PointF p)
        {
            return false;
        }

        public override bool Moving(int now)
        {
            return base.Moving(now) | shown.Moving(now);
        }

        public void Go(double ratio, int now)
        {
            if (ratio < Ratio || Ratio < 0)
                shown = new Glide(Math.Max(0, ratio));
            Ratio = ratio;
            shown.Go(Math.Max(0, ratio), now, Motion(240), Ease.Out);
        }

        protected override void Draw(Painter p, int now)
        {
            float e = p.Em,
                mid = Box.Top + Box.Height / 2;
            bool bar = Ratio >= 0;
            string side = bar ? (int)(shown.At(now) * 100) + "%" + (Detail == "" ? "" : ", " + Detail) : Detail;
            bool two = side != "";
            p.Text(
                Title,
                new RectangleF(Box.Left, two ? mid - (bar ? 1.65f : 1.3f) * e : mid - .7f * e, Box.Width, 1.4f * e),
                1,
                true,
                Side.Left,
                1
            );
            if (two)
                p.Text(side, new RectangleF(Box.Left, mid - (bar ? .35f : -.05f) * e, Box.Width, 1.25f * e), .88f, false, Side.Left, 1);
            if (!bar)
                return;
            var rail = new RectangleF(Box.Left, mid + 1.15f * e, Box.Width, .32f * e);
            p.Fill(rail, .16f * e, 0xFFFFFF, .22);
            p.Fill(
                new RectangleF(rail.Left, rail.Top, Math.Max(rail.Height, rail.Width * (float)shown.At(now)), rail.Height),
                .16f * e,
                p.Look.On[0],
                1
            );
        }
    }
}
