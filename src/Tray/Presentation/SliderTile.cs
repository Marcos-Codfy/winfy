using System;
using System.Drawing;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Controle deslizante de volume ou brilho. O sol abre os raios e as ondas do som acendem conforme o valor;
    /// segurar engrossa o trilho, o botão estica na direção do movimento e as pontas dão um toque de luz.
    /// </summary>
    sealed class SliderTile : Widget
    {
        public Func<double> Value;
        public Action<double> Set;
        public Action Mute;
        public Action More; // botão no fim do trilho, como a lista de saídas de som
        public bool Slim; // só ícone, trilho e valor numa linha, como no aviso das teclas
        Glide shown = new Glide(-1),
            grip = new Glide(0);
        bool dragging,
            dragged,
            atEnd;
        float em = 12;
        readonly Beat tune = new Beat();

        RectangleF Rail(float e)
        {
            if (Slim)
                return new RectangleF(Box.Left + 3 * e, Box.Top + Box.Height / 2 - .25f * e, Box.Width - 6.4f * e, .5f * e);
            return new RectangleF(Box.Left + 3 * e, Box.Top + Box.Height - 1.65f * e, Box.Width - 6 * e, .5f * e);
        }

        public override void Click(PointF at, int now)
        {
            if (dragged)
                return;
            if (OnSpeaker(at))
                Mute();
            else if (OnMore(at))
            {
                tune.Start(now);
                More();
            }
        }

        bool OnMore(PointF at)
        {
            return More != null && at.X > Rail(em).Right + .6f * em;
        }

        bool OnSpeaker(PointF at)
        {
            return Mute != null && at.X < Rail(em).Left - .3f * em;
        }

        public override bool Drag(PointF at, int now)
        {
            if (!dragging && (OnSpeaker(at) || OnMore(at)))
                return false;
            if (!dragging)
            {
                dragging = true;
                atEnd = Value() <= 0 || Value() >= 1;
                grip.Go(1, now, Motion(160), Ease.Out);
            }
            var r = Rail(em);
            Put((at.X - r.Left) / r.Width, now);
            return true;
        }

        public void Release(int now)
        {
            dragged = dragging;
            dragging = false;
            grip.Go(0, now, Motion(420), Ease.Spring);
        }

        public override bool Nudge(int steps, int now)
        {
            Put(Math.Round(Value() * 100 + steps * 5) / 100, now);
            return true;
        }

        public override bool Moving(int now)
        {
            return base.Moving(now) | shown.Moving(now) | grip.Moving(now);
        }

        void Put(double value, int now)
        {
            value = Math.Max(0, Math.Min(1, value));
            Set(value);
            bool end = value <= 0 || value >= 1; // chegou à ponta: gota de luz e o ícone conta
            if (end && !atEnd)
            {
                var r = Rail(em);
                AddDrop(new PointF(r.Left + (float)(r.Width * value), r.Top + r.Height / 2), now);
                Tell(Icon, value > 0, now);
            }
            atEnd = end;
        }

        protected override void Draw(Painter p, int now)
        {
            float e = em = p.Em;
            int tone = p.Tone(Icon);
            if (!Slim)
                p.Fill(Box, Radius, 0xFFFFFF, p.Look.Lift + .05 * hover.At(now));
            bool known = Value() >= 0;
            double value = Math.Max(0, Value());
            if (known && shown.Target < 0)
                shown = new Glide(Still ? value : 0); // ao abrir, enche a partir do zero
            if (known)
                shown.Go(value, now, Motion(dragging ? 90 : 320), Ease.Out);
            float v = (float)Math.Max(0, Math.Min(1, shown.At(now))),
                held = (float)grip.At(now);
            var r = Rail(e);
            float cy = r.Top + r.Height / 2,
                x = r.Left + r.Width * v,
                thick = r.Height * (1 + .7f * held);
            r = new RectangleF(r.Left, cy - thick / 2, r.Width, thick);

            if (Slim)
                p.Text(
                    known ? ((int)Math.Round((dragging ? value : v) * 100)).ToString() : "—",
                    new RectangleF(Box.Right - 3 * e, Box.Top, 2.1f * e, Box.Height),
                    1.1f,
                    true,
                    Side.Right,
                    1
                );
            else
                p.Text(Name, new RectangleF(Box.Left + e, Box.Top + .45f * e, Box.Width / 2, 1.4f * e), 1, true, Side.Left, 1);
            if (!Slim)
                p.Text(
                    known ? (int)Math.Round((dragging ? value : v) * 100) + "%" : "—",
                    new RectangleF(r.Right - 4 * e, Box.Top + .45f * e, 4 * e, 1.4f * e), // no fim do trilho, fora da coluna do botão
                    .9f + .12f * held,
                    held > .5f,
                    Side.Right,
                    1
                );

            var full = new RectangleF(r.Left, r.Top, Math.Max(r.Height, x - r.Left), r.Height);
            p.Fill(r, r.Height, p.Look.Ink, .28);
            if (held > 0)
                p.Fill(RectangleF.Inflate(full, .3f * e * held, .3f * e * held), r.Height + .6f * e, p.Look.Tones[tone], .22 * held);
            p.Fill(full, r.Height, p.Look.Tones[tone], 1);

            float s = 1.4f * e,
                big = 1.5f * e * (.85f + .25f * v);
            DrawIcon(p, Icon, new RectangleF(Box.Left + .95f * e, cy - s / 2, s, s), now, 0, true, v);
            var saved = State;
            State = null; // o da ponta mostra só o máximo, e cresce com o valor
            var tip = new RectangleF(Box.Right - 1.7f * e - big / 2, cy - big / 2, big, big);
            if (Slim) { }
            else if (More == null)
                DrawIcon(p, Icon == "sound" ? "loud" : Icon, tip, now, 0, false);
            else
            {
                float d = 1.8f * e;
                int since;
                bool isOn;
                tune.Read(now, out since, out isOn);
                p.Fill(new RectangleF(Box.Right - 1.6f * e - d / 2, cy - d / 2, d, d), d / 2, 0xFFFFFF, .12 + .1 * hover.At(now));
                p.Icon(
                    "tune",
                    new RectangleF(Box.Right - 1.6f * e - .58f * e, cy - .58f * e, 1.16f * e, 1.16f * e),
                    p.Look.Tones[p.Tone("tune")],
                    p.Look.OnInk,
                    null,
                    true,
                    since,
                    -1,
                    false
                );
            }
            State = saved;

            // O botão estica enquanto ainda está alcançando o valor novo.
            float rush = (float)Math.Min(.55, Math.Abs(value - v) * 4),
                over = (float)hover.At(now);
            float kw = 1.7f * e * (1 + .1f * over + .25f * held + rush),
                kh = 1.1f * e * (1 + .08f * over + .18f * held - .25f * rush);
            var knob = new RectangleF(Math.Max(r.Left - .45f * e, Math.Min(x - kw / 2, r.Right + .45f * e - kw)), cy - kh / 2, kw, kh);
            p.Fill(new RectangleF(knob.X, knob.Y + .1f * e, knob.Width, knob.Height), kh, 0, .28);
            p.Fill(knob, kh, 0xFFFFFF, 1);
        }
    }

    /// <summary>Quando a animação do botão no fim do trilho começou.</summary>
    sealed class Beat
    {
        int began = -1;

        public void Start(int now)
        {
            began = now;
        }

        public void Read(int now, out int since, out bool on)
        {
            since = began == -1 || now - began >= IconMotion.Length("tune") ? -1 : now - began;
            on = true;
        }
    }
}
