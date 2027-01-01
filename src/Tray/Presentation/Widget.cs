using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Algo que reage ao ponteiro. Todo item ganha de graça: crescer ao passar, encolher ao apertar, gota de luz ao soltar,
    /// foco pelo teclado e a animação do ícone. As classes filhas só dizem como é o desenho.
    /// </summary>
    abstract class Widget
    {
        struct Drop
        {
            public PointF At;
            public int Began;
        }

        const int DropLength = 520;
        readonly List<Drop> drops = new List<Drop>();
        protected Glide hover,
            press,
            on;
        int told,
            shaken;
        bool telling,
            toldOn,
            shaking;
        bool started;

        public RectangleF Box;
        public string Name = "",
            Icon = "",
            Hint = "";
        public Func<string> Says; // ajuda que depende do estado; nulo usa Hint
        public string Help
        {
            get { return Says == null ? Hint : Says(); }
        }
        public Action Run,
            Menu; // Menu: botão direito
        public Func<bool> IsOn;
        public bool Focused,
            Enabled = true;
        public float Radius;
        public ScrollArea Area; // lista que rola e contém este item
        public int Born; // instante em que entrou num painel já aberto; zero: veio com o painel
        public Func<TrayState> State;

        public virtual bool Contains(PointF p)
        {
            return Enabled && Box.Contains(p) && (Area == null || Area.Box.Contains(p));
        }

        public void Hover(bool over, int now)
        {
            hover.Go(over ? 1 : 0, now, Motion(180), Ease.Out);
            if (!over)
                Press(false, now);
        }

        public void Press(bool down, int now)
        {
            press.Go(down ? 1 : 0, now, Motion(down ? 90 : 320), down ? Ease.Out : Ease.Spring);
        }

        /// <summary>Conta no ícone o que aconteceu.</summary>
        public virtual void Tell(string icon, bool isOn, int now)
        {
            if (icon != Icon || Still)
                return;
            telling = true;
            told = now;
            toldOn = isOn;
        }

        /// <summary>Posição da animação em curso, para quem desenha a própria imagem.</summary>
        protected Pose Story(int now)
        {
            return telling ? IconMotion.At(Icon, "move", toldOn, now - told) : Pose.Still;
        }

        protected void Playing(int now, out int since, out bool isOn)
        {
            since = telling ? now - told : -1;
            isOn = toldOn;
        }

        public void Shake(int now)
        {
            if (!Still)
            {
                shaking = true;
                shaken = now;
            }
        }

        public void AddDrop(PointF at, int now)
        {
            if (!Still)
                drops.Add(new Drop { At = at, Began = now });
        }

        public virtual void Click(PointF at, int now)
        {
            if (Run != null)
                Run();
        }

        /// <summary>Arrastar: verdadeiro se este item usa o movimento.</summary>
        public virtual bool Drag(PointF at, int now)
        {
            return false;
        }

        public virtual bool Nudge(int steps, int now)
        {
            return false;
        }

        public static bool Still; // "reduzir movimento" ligado no Windows

        protected static int Motion(int ms)
        {
            return Still ? 0 : ms;
        }

        public virtual bool Moving(int now)
        {
            if (telling && now - told >= IconMotion.Length(Icon))
                telling = false;
            if (shaking && now - shaken >= 300)
                shaking = false;
            drops.RemoveAll(d => now - d.Began >= DropLength);
            return telling
                || shaking
                || drops.Count > 0
                || Born != 0 && now - Born < 400
                || hover.Moving(now)
                || press.Moving(now)
                || on.Moving(now);
        }

        public void Paint(Painter p, int now, double enter)
        {
            bool lit = IsOn != null && IsOn();
            if (!started)
            {
                started = true;
                on = new Glide(lit ? 1 : 0);
            }
            on.Go(lit ? 1 : 0, now, Motion(220), Ease.Out);
            if (Area != null && !Box.IntersectsWith(Area.Box))
                return;
            var saved = p.G.Save();
            double alpha = p.Alpha;
            if (Area != null)
                p.G.SetClip(Area.Box, CombineMode.Intersect);
            double size = 1 - .07 * press.At(now),
                dy = 0,
                dx = shaking ? IconMotion.Between((now - shaken) / 300.0, 0, -.06, .06, -.03, 0) * Math.Min(Box.Width, 60 * p.Em / 12) : 0;
            if (enter < 1)
            {
                double k = Ease.Spring.At(enter);
                size *= .7 + .3 * k;
                dy = .4 * Box.Height * (1 - k);
                p.Alpha *= Math.Min(1, enter * 2);
            }
            float cx = Box.Left + Box.Width / 2,
                cy = Box.Top + Box.Height / 2;
            p.G.TranslateTransform(cx + (float)dx, cy + (float)dy);
            p.G.ScaleTransform((float)size, (float)size);
            p.G.TranslateTransform(-cx, -cy);
            Draw(p, now);
            foreach (var d in drops)
                Splash(p, d.At, (now - d.Began) / (double)DropLength);
            if (Focused)
                using (var ring = Painter.Round(RectangleF.Inflate(Box, 2, 2), Radius + 2))
                using (var pen = new Pen(p.Of(p.Look.Light ? 0x5f1f96 : 0x00f5d4, 1), Math.Max(2, p.Em / 7)))
                    p.G.DrawPath(pen, ring);
            p.G.Restore(saved);
            p.Alpha = alpha;
        }

        void Splash(Painter p, PointF at, double t)
        {
            float r = (float)(Ease.Out.At(t) * 4 * p.Em);
            if (r < 1)
                return;
            using (var circle = new GraphicsPath())
            using (var shape = Painter.Round(Box, Radius))
            {
                circle.AddEllipse(at.X - r, at.Y - r, 2 * r, 2 * r);
                using (
                    var b = new PathGradientBrush(circle)
                    {
                        CenterColor = p.Of(0xFFFFFF, .5 * (1 - t)),
                        SurroundColors = new[] { p.Of(0xFFFFFF, 0) },
                    }
                )
                {
                    var saved = p.G.Save();
                    p.G.SetClip(shape, CombineMode.Intersect);
                    p.G.FillPath(b, circle);
                    p.G.Restore(saved);
                }
            }
        }

        protected abstract void Draw(Painter p, int now);

        /// <summary>Ícone do item: cresce e sobe um pouco com o ponteiro em cima.</summary>
        protected void DrawIcon(Painter p, string name, RectangleF box, int now, double lit, bool animated, double level = -1)
        {
            int tone = p.Tone(name);
            int color = Contrast.Mix(p.Look.Tones[tone], p.Look.OnInk, lit),
                cut = Contrast.Mix(p.Look.OnInk, p.Look.On[tone], lit);
            float h = (float)hover.At(now),
                grow = box.Height * .07f * h;
            box = RectangleF.Inflate(box, box.Width * .07f * h, grow);
            box.Offset(0, -box.Height * .05f * h);
            var s = State == null ? null : State();
            p.Icon(
                name,
                box,
                color,
                cut,
                s == null ? (Func<string, double>)null : r => s.Shown(name, r),
                toldOn,
                animated && telling ? now - told : -1,
                s == null ? -1 : s.Battery,
                s != null && s.Charging,
                level
            );
        }

        protected void DrawTile(Painter p, int now, double lit, int tone)
        {
            double h = hover.At(now);
            if (lit < 1)
                p.Fill(Box, Radius, 0xFFFFFF, (p.Look.Lift + .08 * h) * (1 - lit));
            if (lit > 0)
            {
                p.Fill(Box, Radius, p.Look.On[tone], lit);
                if (h > 0)
                    p.Fill(Box, Radius, 0xFFFFFF, .14 * h * lit);
            }
        }

        protected static RectangleF Middle(RectangleF box, float w, float h)
        {
            return new RectangleF(box.Left + (box.Width - w) / 2, box.Top + (box.Height - h) / 2, w, h);
        }
    }
}
