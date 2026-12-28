using System;
using System.Drawing;
using System.Windows.Forms;
using Winfy.Desktop.Domain;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Roleta em gotas de vidro. Serve à conversão, que não pode tirar o foco de quem arrasta, e às ferramentas.</summary>
    sealed class WheelWindow : GlassWindow
    {
        readonly bool keyboard;
        readonly GlassMaker glass;
        readonly WheelMotion motion = new WheelMotion();
        readonly WheelFace face = new WheelFace();
        bool armed;
        Point center;

        /// <summary>Escolha por clique ou teclado; -1 é desistir.</summary>
        public event Action<int> Picked = delegate { };
        public int Index
        {
            get { return face.Index; }
        }

        /// <summary>Aberta e aceitando escolha.</summary>
        public bool Ready
        {
            get { return Visible && !motion.Closing && face.Count > 0; }
        }

        public WheelWindow(string name, bool keyboard, PaintKit kit, GlassMaker glass, Func<int> now, Action wake)
            : base(name, keyboard, kit, now, wake)
        {
            this.keyboard = keyboard;
            this.glass = glass;
        }

        /// <summary>Janela invisível sob o ponteiro, para o Windows dizer o que está sendo arrastado.</summary>
        public void Probe(Spot pointer)
        {
            K = pointer.Scale;
            Em = 12 * K;
            face.Clear();
            motion.Reset();
            Sheet = null;
            int r = (int)(24 * K);
            SetBounds(new Rectangle(pointer.At.X - r, pointer.At.Y - r, 2 * r, 2 * r));
            using (var g = Graphics.FromImage(Surface))
            {
                g.Clear(Color.Transparent);
                g.FillEllipse(Brushes.Transparent, 0, 0, 1, 1);
                using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0)))
                    g.FillRectangle(b, 0, 0, 2 * r, 2 * r);
            }
            Push(255);
            Show();
        }

        public bool Probing
        {
            get { return Visible && face.Count == 0; }
        }

        /// <param name="words">O que o meio diz sem nada escolhido: título, ajuda e como desistir.</param>
        public void Open(WheelItem[] list, string[] words, Spot pointer)
        {
            K = pointer.Scale;
            Em = 12 * K;
            armed = false;
            motion.Open(Clock());
            center = Bubbles.Fit(pointer.At, pointer.Screen, K);
            int r = (int)Math.Ceiling(Bubbles.Reach * K);
            var bounds = new Rectangle(center.X - r, center.Y - r, 2 * r, 2 * r);
            var behind = glass.Read(bounds, IntPtr.Zero);
            SetBounds(bounds);
            face.Lay(list, words, r, K);
            Sheet = glass.Make(behind, bounds, pointer.Screen, face.Panes, 1000, K);
            Replace(face.Widgets);
            Render(Clock());
            Show();
            Wake();
        }

        /// <summary>Aponta para um lugar da tela. Verdadeiro se há uma gota nessa direção.</summary>
        public bool Aim(Point screen)
        {
            if (!Ready)
                return false;
            Select(Bubbles.At((screen.X - center.X) / (double)K, (screen.Y - center.Y) / (double)K, face.Count));
            return Index >= 0;
        }

        void Select(int i)
        {
            if (face.Select(i, Clock()))
                Wake();
        }

        public void Close(bool done)
        {
            if (!Visible || motion.Closing)
                return;
            if (face.Count == 0)
            {
                Hide();
                return;
            }
            motion.Close(done, Clock());
            Wake();
        }

        void Pick(int i)
        {
            if (Ready)
                Picked(i);
        }

        protected override bool Hot
        {
            get { return Index >= 0; }
        }

        protected override void OnMove(Point at)
        {
            base.OnMove(at);
            Aim(new Point(at.X + Bounds.X, at.Y + Bounds.Y));
        }

        protected override void OnLeave()
        {
            base.OnLeave();
            if (Ready)
                Select(-1);
        }

        protected override void OnDown(Point at)
        {
            armed = true;
            OnMove(at);
            face.Press(true, Clock());
            Wake();
        }

        protected override void OnUp(Point at)
        {
            if (!armed)
                return;
            armed = false;
            face.Press(false, Clock());
            OnMove(at);
            Pick(Index);
        }

        protected override void OnMenu(Point at)
        {
            Pick(-1);
        }

        protected override void OnWheel(Point at, int steps)
        {
            Step(-steps);
        }

        protected override void OnDeactivate()
        {
            if (keyboard)
                Pick(-1);
        }

        protected override bool OnKey(Keys key, bool shift)
        {
            if (key == Keys.Escape)
                Pick(-1);
            else if (key == Keys.Enter)
                Pick(Index);
            else if (key == Keys.Right || key == Keys.Down || key == Keys.Tab && !shift)
                Step(1);
            else if (key == Keys.Left || key == Keys.Up || key == Keys.Tab)
                Step(-1);
            else if (key >= Keys.D1 && key < Keys.D1 + face.Count)
                Pick(key - Keys.D1);
            else
                return false;
            return true;
        }

        void Step(int by)
        {
            if (Ready)
                Select(face.Next(by));
        }

        protected override bool Entering(int now)
        {
            return motion.Moving(now);
        }

        public override bool Frame()
        {
            if (motion.Ended(Clock()))
            {
                motion.Reset();
                face.Clear();
                Hide();
                Sheet = null;
                Replace(new Widget[0]);
                return false;
            }
            return Sheet != null && base.Frame();
        }

        protected override void Render(int now)
        {
            if (Sheet == null)
                return;
            double size,
                fade;
            motion.At(now, out size, out fade);
            DrawStretched(now, new PointF(Bounds.Width / 2f, Bounds.Height / 2f), size, size, fade);
        }
    }
}
