using System;
using System.Drawing;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Wheel.Presentation
{
    /// <summary>O que uma gota mostra.</summary>
    sealed class WheelItem
    {
        public string Icon = "",
            Name,
            Tag = "";
        public Func<string> Note = () => "";
        public bool Live;
    }

    /// <summary>Área que recebe o arquivo entre as gotas. Quase invisível: sem ela, soltar no vão cairia na pasta de trás.</summary>
    sealed class Backdrop : Widget
    {
        public override bool Contains(PointF p)
        {
            return false;
        }

        protected override void Draw(Painter p, int now)
        {
            using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0)))
                p.G.FillEllipse(b, Box);
        }
    }

    /// <summary>Uma gota: ícone e nome, ou só o nome do formato.</summary>
    sealed class Bubble : Widget
    {
        public WheelItem Item;

        public override bool Contains(PointF p)
        {
            return false;
        } // quem escolhe é a direção do ponteiro

        protected override void Draw(Painter p, int now)
        {
            double lit = on.At(now);
            float e = p.Em;
            int ink = Contrast.Mix(p.Look.Ink, p.Look.OnInk, lit);
            var box = RectangleF.Inflate(Box, .5f * e * (float)lit, .5f * e * (float)lit);
            float r = box.Width / 2;
            if (Item.Live && lit < 1)
                p.Fill(box, r, 0xFFFFFF, .16 * (1 - lit));
            p.Fill(box, r, p.Look.On[0], lit);
            if (Item.Icon == "")
            {
                p.Text(Item.Name, Box, 1.45f, true, Side.Center, 1, ink);
                return;
            }
            float s = 1.95f * e;
            DrawIcon(p, Item.Icon, new RectangleF(Box.Left + (Box.Width - s) / 2, Box.Top + 1.55f * e, s, s), now, lit, false);
            p.Text(Item.Name, new RectangleF(Box.Left, Box.Top + 3.85f * e, Box.Width, 1.4f * e), .96f, true, Side.Center, 1, ink);
            if (Item.Live)
                p.Fill(new RectangleF(Box.Left + Box.Width / 2 - .25f * e, Box.Top + .75f * e, .5f * e, .5f * e), .25f * e, ink, 1);
        }
    }

    /// <summary>Meio da roleta: diz o que vai acontecer antes de a pessoa soltar.</summary>
    sealed class Hub : Widget
    {
        public Func<string[]> Lines = () => new[] { "", "", "" };

        public override bool Contains(PointF p)
        {
            return false;
        }

        protected override void Draw(Painter p, int now)
        {
            float e = p.Em,
                w = Box.Width - 2f * e,
                x = Box.Left + e,
                y = Box.Top + Box.Height / 2;
            var t = Lines();
            p.Fill(Box, Box.Width / 2, p.Look.Tint, .45);
            bool last = t[2] != "";
            p.Text(t[0], new RectangleF(x, y - (last ? 2.9f : 2.3f) * e, w, 1.6f * e), 1.18f, true, Side.Center, 1);
            p.Wrapped(t[1], new RectangleF(x, y - (last ? 1.3f : .7f) * e, w, 2.6f * e), .96f, Side.Center);
            if (last)
                p.Text(t[2], new RectangleF(x, y + 1.45f * e, w, 1.3f * e), .96f, true, Side.Center, 1);
        }
    }
}
