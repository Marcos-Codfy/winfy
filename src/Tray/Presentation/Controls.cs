using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Linha de uma lista: ícone, nome, situação e um sinal à direita. Enquanto trabalha, um arco gira em volta do ícone.</summary>
    sealed class ListRow : Widget
    {
        public string Detail = "",
            Mark = "";
        public bool Busy,
            Opened;
        public Func<string, double> Shown; // quanto cada parte do ícone aparece, como as barras do sinal

        public override bool Moving(int now)
        {
            return base.Moving(now) | Busy && !Still;
        }

        protected override void Draw(Painter p, int now)
        {
            double lit = on.At(now),
                h = hover.At(now);
            float e = p.Em,
                d = 2.2f * e,
                s = 1.45f * e;
            int tone = p.Tone(Icon);
            p.Fill(Box, Radius, 0xFFFFFF, p.Look.Lift * (Opened ? 1.4 : .75) + .08 * h);
            var circle = new RectangleF(Box.Left + .5f * e, Box.Top + (Box.Height - d) / 2, d, d);
            p.Fill(circle, d / 2, 0xFFFFFF, .12 * (1 - lit));
            p.Fill(circle, d / 2, p.Look.On[tone], lit);
            int color = Contrast.Mix(p.Look.Tones[tone], p.Look.OnInk, lit),
                cut = Contrast.Mix(p.Look.OnInk, p.Look.On[tone], lit);
            int since;
            bool isOn;
            Playing(now, out since, out isOn);
            float grow = (float)h * .06f * s;
            p.Icon(Icon, RectangleF.Inflate(Middle(circle, s, s), grow, grow), color, cut, Shown, isOn, since, -1, false);
            if (Busy)
                using (var pen = new Pen(p.Of(p.Look.Tones[tone], 1), .2f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    p.G.DrawArc(pen, RectangleF.Inflate(circle, .12f * e, .12f * e), Still ? 0 : now % 900 * .4f, 100);
            float left = circle.Right + .65f * e,
                w = Box.Right - left - (Mark == "" ? .6f : 2.2f) * e,
                mid = Box.Top + Box.Height / 2;
            p.Text(Name, new RectangleF(left, Detail == "" ? mid - .7f * e : mid - 1.25f * e, w, 1.4f * e), 1, true, Side.Left, 1);
            if (Detail != "")
                p.Text(Detail, new RectangleF(left, mid + .02f * e, w, 1.2f * e), .86f, false, Side.Left, 1);
            if (Mark != "")
                p.Icon(
                    Mark,
                    new RectangleF(Box.Right - 1.9f * e, mid - .6f * e, 1.2f * e, 1.2f * e),
                    p.Look.Ink,
                    p.Look.OnInk,
                    null,
                    true,
                    -1,
                    -1,
                    false
                );
        }
    }

    /// <summary>Botão com texto. O principal usa a cor de destaque; "Check" mostra uma opção que liga e desliga.</summary>
    sealed class TextButton : Widget
    {
        public bool Main;

        protected override void Draw(Painter p, int now)
        {
            double h = hover.At(now),
                a = p.Alpha;
            float e = p.Em;
            int tone = p.Tone("wifi");
            if (!Enabled)
                p.Alpha *= .55;
            p.Fill(Box, Radius, Main ? p.Look.On[tone] : 0xFFFFFF, Main ? 1 : p.Look.Lift + .1 * h);
            if (Main && h > 0)
                p.Fill(Box, Radius, 0xFFFFFF, .16 * h);
            if (Icon == "")
                p.Text(Name, Box, 1, true, Side.Center, 1, Main ? p.Look.OnInk : (int?)null);
            else
            {
                float w = p.Measure(Name, 1, true),
                    left = Box.Left + (Box.Width - w - 1.9f * e) / 2;
                DrawIcon(p, Icon, new RectangleF(left, Box.Top + (Box.Height - 1.4f * e) / 2, 1.4f * e, 1.4f * e), now, Main ? 1 : 0, true);
                p.Text(
                    Name,
                    new RectangleF(left + 1.9f * e, Box.Top, w + e, Box.Height),
                    1,
                    true,
                    Side.Left,
                    1,
                    Main ? p.Look.OnInk : (int?)null
                );
            }
            p.Alpha = a;
        }
    }

    /// <summary>Chave liga e desliga, com nome opcional à esquerda.</summary>
    sealed class Toggle : Widget
    {
        protected override void Draw(Painter p, int now)
        {
            double lit = on.At(now),
                h = hover.At(now);
            float e = p.Em,
                w = 3 * e,
                high = 1.6f * e,
                y = Box.Top + (Box.Height - high) / 2;
            int tone = p.Tone("wifi");
            var rail = new RectangleF(Box.Right - w, y, w, high);
            p.Fill(rail, high, p.Look.Ink, (.28 + .08 * h) * (1 - lit));
            p.Fill(rail, high, p.Look.On[tone], lit);
            float d = 1.16f * e * (1 + .08f * (float)h),
                stretch = (float)(press.At(now) * .35 * e),
                x = rail.Left + .22f * e + (float)lit * (w - 1.16f * e - .44f * e - stretch);
            p.Fill(new RectangleF(x, y + (high - d) / 2, d + stretch, d), d, Contrast.Mix(0xFFFFFF, p.Look.OnInk, lit), 1);
            if (Name != "" && Box.Width > w + e)
                p.Text(Name, new RectangleF(Box.Left, Box.Top, Box.Width - w - .5f * e, Box.Height), .94f, false, Side.Left, 1);
        }
    }

    /// <summary>Campo de senha. O texto fica só na memória e some quando o painel fecha.</summary>
    sealed class TextField : Widget
    {
        const int Longest = 64;
        public string Text = "",
            Placeholder = "";
        public bool Open; // mostra os caracteres
        public Action Enter = delegate { },
            Edited = delegate { };
        float eye;

        public void Type(char c)
        {
            if (c == '\b')
            {
                if (Text.Length > 0)
                    Text = Text.Substring(0, Text.Length - 1);
            }
            else if (c == 22)
                Add(Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""); // Ctrl+V
            else if (c == 127)
                Text = ""; // Ctrl+Backspace
            else if (!char.IsControl(c))
                Add(c.ToString());
            else
                return;
            Edited();
        }

        void Add(string more)
        {
            Text = (Text + more).Length > Longest ? (Text + more).Substring(0, Longest) : Text + more;
        }

        public void Submit()
        {
            Enter();
        }

        public override void Click(PointF at, int now)
        {
            if (at.X >= eye)
                Open = !Open;
            Focused = true;
        }

        protected override void Draw(Painter p, int now)
        {
            float e = p.Em;
            eye = Box.Right - 2.4f * e;
            p.Fill(Box, Radius, p.Look.Light ? 0xFFFFFF : 0x000000, p.Look.Light ? .5 : .28);
            string shown = Open ? Text : new string('•', Text.Length);
            float wide = eye - Box.Left - 1.1f * e,
                w = p.Measure(shown, 1, false);
            while (w > wide && shown.Length > 1)
            {
                shown = shown.Substring(1);
                w = p.Measure(shown, 1, false);
            }
            var line = new RectangleF(Box.Left + .8f * e, Box.Top, wide + .4f * e, Box.Height);
            if (Text == "")
                p.Text(Placeholder, line, .94f, false, Side.Left, 1);
            else
                p.Text(shown, line, 1, false, Side.Left, 1);
            if (Focused)
                p.Fill(
                    new RectangleF(
                        line.Left + (Text == "" ? -.15f * e : w + .12f * e),
                        Box.Top + (Box.Height - 1.4f * e) / 2,
                        Math.Max(1, .11f * e),
                        1.4f * e
                    ),
                    0,
                    p.Look.Ink,
                    1
                );
            DrawIcon(
                p,
                Open ? "eyeoff" : "eye",
                new RectangleF(eye + .3f * e, Box.Top + (Box.Height - 1.35f * e) / 2, 1.35f * e, 1.35f * e),
                now,
                0,
                false
            );
        }
    }

    /// <summary>Aviso em até três linhas, para lista vazia ou explicação.</summary>
    sealed class Note : Widget
    {
        public string Text = "";
        public Side Side = Side.Center;

        public override bool Contains(PointF p)
        {
            return false;
        }

        protected override void Draw(Painter p, int now)
        {
            p.Wrapped(Text, Box, .94f, Side);
        }
    }
}
