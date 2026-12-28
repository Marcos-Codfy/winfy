using System;
using System.Drawing;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Volta para a tela anterior do painel. A tecla Esc aciona este botão quando ele existe.</summary>
    sealed class BackButton : MiniButton
    {
        public BackButton()
        {
            Icon = "back";
            Name = "Voltar";
        }
    }

    /// <summary>Botão pequeno sem fundo próprio, como os da música.</summary>
    class MiniButton : Widget
    {
        public Func<string> Changing; // ícone que depende do estado, como tocar e pausar
        public float Size = 1.35f;

        protected override void Draw(Painter p, int now)
        {
            if (Changing != null)
                Icon = Changing();
            p.Fill(Box, Radius, 0xFFFFFF, .16 * hover.At(now));
            float s = Size * p.Em;
            double a = p.Alpha;
            if (!Enabled)
                p.Alpha *= .4;
            DrawIcon(p, Icon, Middle(Box, s, s), now, 0, true);
            p.Alpha = a;
        }
    }

    /// <summary>Trecho clicável da ilha. O conteúdo é desenhado por quem monta.</summary>
    sealed class Segment : Widget
    {
        public Action<Segment, Painter, int> Content;
        public Glide Turn = new Glide(0);
        string text = "";
        int rolled = -10000;

        public override bool Moving(int now)
        {
            return base.Moving(now) | Turn.Moving(now) | now - rolled < 300;
        }

        public void Roll(int now)
        {
            if (!Still)
                rolled = now;
        }

        /// <summary>Texto que troca rolando, como um contador.</summary>
        public void Rolling(Painter p, string now, RectangleF box, Side side, int time)
        {
            if (now != text)
            {
                if (text != "")
                    Roll(time);
                text = now;
            }
            double t = time - rolled < 300 ? Ease.Spring.At((time - rolled) / 280.0) : 1;
            box.Offset(0, (float)(.7 * p.Em * (1 - t)));
            p.Text(now, box, 1, true, side, Math.Min(1, t));
        }

        public void IconAt(Painter p, string name, RectangleF box, int now)
        {
            DrawPart(p, name, box, now);
        }

        void DrawPart(Painter p, string name, RectangleF box, int now)
        {
            int since;
            bool isOn;
            bool live = told.TryGetValue(name, out since) && now - since < IconMotion.Length(name);
            toldOn.TryGetValue(name, out isOn);
            var s = State();
            int tone = p.Tone(name);
            float h = (float)hover.At(now);
            box = RectangleF.Inflate(box, box.Width * .06f * h, box.Height * .06f * h);
            box.Offset(0, -box.Height * .04f * h);
            p.Icon(
                name,
                box,
                p.Look.Tones[tone],
                p.Look.OnInk,
                r => s.Shown(name, r),
                isOn,
                live ? now - since : -1,
                s.Battery,
                s.Charging
            );
        }

        readonly System.Collections.Generic.Dictionary<string, int> told = new System.Collections.Generic.Dictionary<string, int>();
        readonly System.Collections.Generic.Dictionary<string, bool> toldOn = new System.Collections.Generic.Dictionary<string, bool>();
        public string[] Holds = new string[0];

        public override void Tell(string icon, bool isOn, int now)
        {
            if (Still || Array.IndexOf(Holds, icon) < 0)
                return;
            told[icon] = now;
            toldOn[icon] = isOn;
            Icon = icon;
            base.Tell(icon, isOn, now);
        }

        protected override void Draw(Painter p, int now)
        {
            double h = Math.Max(hover.At(now) * .14, on.At(now) * .2);
            if (h > 0)
                p.Fill(RectangleF.Inflate(Box, 0, -.25f * p.Em), Radius, p.Look.Light ? 0x120924 : 0xFFFFFF, p.Look.Light ? h * .6 : h);
            Content(this, p, now);
        }
    }
}
