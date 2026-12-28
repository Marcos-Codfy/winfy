using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Roleta em gotas de vidro. Serve à conversão, que não pode tirar o foco de quem arrasta, e às ferramentas.</summary>
    sealed class WheelWindow : GlassWindow
    {
        const int OpenTime = 340,
            CloseTime = 150,
            ChooseTime = 240;
        readonly bool keyboard;
        readonly Backdrop back = new Backdrop();
        readonly Hub hub = new Hub();
        WheelItem[] items = new WheelItem[0];
        Bubble[] bubbles = new Bubble[0];
        string title = "",
            idle = "",
            cancel = "";
        int opened,
            closing = -1;
        bool chosen,
            armed;
        Point center;

        /// <summary>Escolha por clique ou teclado; -1 é desistir.</summary>
        public event Action<int> Picked = delegate { };
        public int Index { get; private set; }

        /// <summary>Aberta e aceitando escolha.</summary>
        public bool Open
        {
            get { return Visible && closing == -1 && items.Length > 0; }
        }

        public WheelWindow(string name, bool keyboard, PaintKit kit, Func<int> now, Action wake)
            : base(name, keyboard, kit, now, wake)
        {
            this.keyboard = keyboard;
            hub.Lines = Center;
            Index = -1;
        }

        /// <summary>Janela invisível sob o ponteiro, para o Windows dizer o que está sendo arrastado.</summary>
        public void Probe(Point at, float scale)
        {
            K = scale;
            Em = 12 * K;
            items = new WheelItem[0];
            closing = -1;
            Sheet = null;
            int r = (int)(24 * K);
            SetBounds(new Rectangle(at.X - r, at.Y - r, 2 * r, 2 * r));
            back.Box = new RectangleF(0, 0, 2 * r, 2 * r);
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
            get { return Visible && items.Length == 0; }
        }

        public void Open_(WheelItem[] list, string heading, string help, string giveUp, Point at, Rectangle screen, float scale)
        {
            K = scale;
            Em = 12 * K;
            items = list;
            title = heading;
            idle = help;
            cancel = giveUp;
            Index = -1;
            closing = -1;
            chosen = armed = false;
            opened = Clock();
            center = Bubbles.Fit(at, screen, K);
            int r = (int)Math.Ceiling(Bubbles.Reach * K);
            var bounds = new Rectangle(center.X - r, center.Y - r, 2 * r, 2 * r);
            var pixels = ScreenSampler.Read(bounds, IntPtr.Zero) ?? new int[bounds.Width * bounds.Height];
            SetBounds(bounds);
            Func<PointF, double, Rectangle> disc = (c, size) =>
            {
                int d = (int)Math.Round(size * K);
                return new Rectangle((int)Math.Round(r + c.X * K) - d, (int)Math.Round(r + c.Y * K) - d, 2 * d, 2 * d);
            };
            bubbles = list.Select(
                    (it, i) =>
                        new Bubble
                        {
                            Item = it,
                            Icon = it.Icon,
                            Box = disc(Bubbles.Center(i, list.Length), Bubbles.Radius),
                            Radius = (float)(Bubbles.Radius * K),
                            IsOn = () => Index == i,
                        }
                )
                .ToArray();
            hub.Box = disc(PointF.Empty, Bubbles.Hub);
            hub.Radius = (float)(Bubbles.Hub * K);
            back.Box = new RectangleF(0, 0, 2 * r, 2 * r);
            var valid = Rectangle.Intersect(bounds, screen);
            valid.Offset(-bounds.X, -bounds.Y);
            Sheet = new GlassSheet(
                pixels,
                bounds.Size,
                valid,
                bubbles.Select(b => Rectangle.Round(b.Box)).Concat(new[] { Rectangle.Round(hub.Box) }).ToArray(),
                1000,
                Kit.Look,
                K,
                0
            );
            Replace(
                new Widget[] { back }
                    .Concat(bubbles)
                    .Concat(new Widget[] { hub })
            );
            Render(Clock());
            Show();
            Wake();
        }

        string[] Center()
        {
            if (Index < 0 || Index >= items.Length)
                return new[] { title, idle, cancel };
            var it = items[Index];
            return new[] { it.Name, it.Note(), it.Tag };
        }

        /// <summary>Aponta para um lugar da tela. Verdadeiro se há uma gota nessa direção.</summary>
        public bool Aim(Point screen)
        {
            if (!Open)
                return false;
            Select(Bubbles.At((screen.X - center.X) / (double)K, (screen.Y - center.Y) / (double)K, items.Length));
            return Index >= 0;
        }

        void Select(int i)
        {
            if (i == Index)
                return;
            int now = Clock();
            if (Index >= 0)
                bubbles[Index].Hover(false, now);
            Index = i;
            if (i >= 0)
                bubbles[i].Hover(true, now);
            Wake();
        }

        public void Close(bool done)
        {
            if (!Visible || closing != -1)
                return;
            if (items.Length == 0)
            {
                Hide();
                return;
            }
            chosen = done;
            closing = Clock();
            Wake();
        }

        void Pick(int i)
        {
            if (!Open)
                return;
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
            if (Open)
                Select(-1);
        }

        protected override void OnDown(Point at)
        {
            armed = true;
            OnMove(at);
            if (Index >= 0)
            {
                bubbles[Index].Press(true, Clock());
                Wake();
            }
        }

        protected override void OnUp(Point at)
        {
            if (!armed)
                return;
            armed = false;
            if (Index >= 0)
                bubbles[Index].Press(false, Clock());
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
            else if (key >= Keys.D1 && key < Keys.D1 + items.Length)
                Pick(key - Keys.D1);
            else
                return false;
            return true;
        }

        void Step(int by)
        {
            if (Open)
                Select(Index < 0 ? (by > 0 ? 0 : items.Length - 1) : ((Index + by) % items.Length + items.Length) % items.Length);
        }

        protected override bool Entering(int now)
        {
            return closing != -1 || !Widget.Still && now - opened < OpenTime;
        }

        public override bool Frame()
        {
            if (closing != -1 && (Widget.Still || Clock() - closing >= (chosen ? ChooseTime : CloseTime)))
            {
                closing = -1;
                items = new WheelItem[0];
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
            double size = 1,
                fade = 1;
            if (closing != -1)
            {
                double t = (now - closing) / (double)(chosen ? ChooseTime : CloseTime),
                    k = Ease.In.At(t);
                size = chosen && t < .3 ? 1 + .12 * t : 1 - .35 * k;
                fade = 1 - k;
            }
            else if (!Widget.Still && now - opened < OpenTime)
            {
                double t = (now - opened) / (double)OpenTime;
                size = Math.Min(1.12, .35 + .65 * Ease.Grow.At(t));
                fade = Math.Min(1, .1 + t * 2.6);
            }
            DrawStretched(now, new PointF(Bounds.Width / 2f, Bounds.Height / 2f), size, size, fade);
        }
    }
}
