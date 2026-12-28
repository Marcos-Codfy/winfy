using System;
using System.Drawing;
using Winfy.Desktop.Domain;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Pílula acima da barra: andamento da conversão e avisos das ferramentas, com um botão quando há o que fazer.</summary>
    sealed class StatusWindow : GlassWindow
    {
        const int GrowTime = 360,
            SinkTime = 200,
            Again = 1500;
        readonly GlassMaker glass;
        readonly StatusLine line = new StatusLine();
        readonly TextButton button = new TextButton();
        int opened,
            closing = -1,
            until,
            sampled;
        bool over,
            stays;
        Rectangle box,
            screen;

        public StatusWindow(PaintKit kit, GlassMaker glass, Func<int> now, Action wake)
            : base("Winfy Andamento", false, kit, now, wake)
        {
            this.glass = glass;
        }

        /// <param name="ratio">De 0 a 1 enquanto trabalha; negativo sem andamento.</param>
        /// <param name="stay">Tempo na tela; zero fica até a próxima mensagem.</param>
        /// <param name="bar">Meio do topo da barra de tarefas.</param>
        public void Tell(string title, string detail, double ratio, string action, Action run, int stay, Spot bar)
        {
            int now = Clock();
            bool fresh = !Visible || closing != -1;
            screen = bar.Screen;
            if (!Visible)
                Open(bar);
            if (fresh)
            {
                closing = -1;
                opened = now;
                line.Ratio = -1;
            }
            line.Title = title;
            line.Detail = detail ?? "";
            line.Go(ratio, now);
            until = now + stay;
            stays = stay == 0;
            float gap = 1.5f * Em,
                w = action == null ? 0 : 6.6f * Em,
                h = 2.6f * Em;
            line.Box = new RectangleF(box.Left + gap, box.Top, box.Width - 2 * gap - (w > 0 ? w + .8f * Em - .4f * Em : 0), box.Height);
            button.Box = new RectangleF(box.Right - w - .75f * Em, box.Top + (box.Height - h) / 2, w, h);
            button.Radius = h / 2;
            button.Name = action ?? "";
            button.Run = run;
            Replace(action == null ? new Widget[] { line } : new Widget[] { line, button });
            if (!Visible)
            {
                Render(now);
                Show();
            }
        }

        void Open(Spot bar)
        {
            K = bar.Scale;
            Em = 13 * K;
            int m = (int)(18 * K),
                w = (int)(27 * Em),
                h = (int)(4.4 * Em);
            box = new Rectangle(m, m, w, h);
            SetBounds(new Rectangle(bar.At.X - w / 2 - m, bar.At.Y - (int)(70 * K) - h - m, w + 2 * m, h + 2 * m)); // acima do aviso de volume
            Sample(IntPtr.Zero);
        }

        void Sample(IntPtr own)
        {
            var pixels = glass.Read(Bounds, own);
            sampled = Clock();
            if (pixels != null || own == IntPtr.Zero)
                Sheet = glass.Make(pixels, Bounds, screen, new[] { box }, box.Height / 2.0, K);
        }

        public void Tick()
        {
            if (!Visible || closing != -1)
                return;
            if (!stays && !over && Clock() - until > 0)
            {
                closing = Clock();
                Wake();
            }
            else if (stays && Clock() - sampled > Again)
            {
                Sample(Handle);
                Wake();
            } // conversão longa: o fundo pode ter mudado
        }

        protected override void OnMove(Point at)
        {
            over = true;
            base.OnMove(at);
        }

        protected override void OnLeave()
        {
            over = false;
            until = Math.Max(until, Clock() + 900);
            base.OnLeave();
        }

        protected override bool Entering(int now)
        {
            return closing != -1 || !Widget.Still && now - opened < GrowTime;
        }

        public override bool Frame()
        {
            if (closing != -1 && (Widget.Still || Clock() - closing >= SinkTime))
            {
                closing = -1;
                over = false;
                Hide();
                Sheet = null;
                return false;
            }
            return base.Frame();
        }

        protected override void Render(int now)
        {
            if (Sheet == null)
                return;
            double sx = 1,
                sy = 1,
                fade = 1;
            if (closing != -1)
            {
                double t = Ease.In.At((now - closing) / (double)SinkTime);
                sx = sy = 1 - .4 * t;
                fade = 1 - t;
            }
            else if (!Widget.Still && now - opened < GrowTime)
            {
                double x = (now - opened) / (double)GrowTime,
                    t = Ease.Grow.At(x);
                sx = .4 + .6 * t;
                sy = .6 + .4 * t;
                fade = Math.Min(1, .15 + x * 3);
            }
            DrawStretched(now, new PointF(Bounds.Width / 2f, box.Bottom), sx, sy, fade);
        }
    }
}
