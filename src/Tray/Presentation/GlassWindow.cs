using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Janela de vidro com itens clicáveis: entrega o ponteiro ao item certo e só redesenha quando algo muda.</summary>
    abstract class GlassWindow : LayeredWindow
    {
        protected readonly List<Widget> Items = new List<Widget>();
        protected readonly PaintKit Kit;
        protected readonly Func<int> Clock;
        protected GlassSheet Sheet;
        protected float K = 1,
            Em = 12;
        readonly Action wake;
        Widget over,
            held;
        Point pointer;
        readonly Shine shine = new Shine();
        bool dirty = true,
            inside;

        protected GlassWindow(
            string title,
            bool takesFocus,
            PaintKit kit,
            Func<int> clock,
            Action wake,
            bool through = false,
            IntPtr owner = default(IntPtr)
        )
            : base(title, takesFocus, through, owner)
        {
            Kit = kit;
            Clock = clock;
            this.wake = wake;
        }

        protected int Edge
        {
            get { return (int)Math.Round(10 * K); }
        }
        protected override bool Hot
        {
            get { return over != null; }
        }
        public Widget Over
        {
            get { return over; }
        }

        public void Wake()
        {
            dirty = true;
            wake();
        }

        public void Tell(string icon, bool on)
        {
            foreach (var w in Items)
                w.Tell(icon, on, Clock());
            Wake();
        }

        public void Shake(string icon)
        {
            foreach (var w in Items.Where(w => w.Icon == icon))
                w.Shake(Clock());
            Wake();
        }

        /// <summary>Troca os itens; os que continuam mantêm a animação em curso.</summary>
        protected void Replace(IEnumerable<Widget> fresh)
        {
            Items.Clear();
            Items.AddRange(fresh);
            if (over != null && !Items.Contains(over))
                over = null;
            if (held != null && !Items.Contains(held))
                held = null;
            Wake();
        }

        Widget Find(Point p)
        {
            return Items.LastOrDefault(w => w.Contains(p));
        }

        void Point(Widget w)
        {
            if (w == over)
                return;
            int now = Clock();
            if (over != null)
                over.Hover(false, now);
            over = w;
            if (over != null)
                over.Hover(true, now);
        }

        protected override void OnMove(Point at)
        {
            int now = Clock();
            pointer = at;
            inside = true;
            shine.Follow(at, Bounds.Size, Sheet != null, now);
            if (held != null)
                held.Drag(at, now);
            else
                Point(Find(at));
            Wake();
        }

        protected override void OnLeave()
        {
            inside = false;
            if (held == null)
                Point(null);
            shine.Fade(Clock());
            Wake();
        }

        protected override void OnDown(Point at)
        {
            held = Find(at);
            foreach (var w in Items)
                w.Focused = false;
            if (held != null)
            {
                held.Press(true, Clock());
                held.Drag(at, Clock());
            }
            Wake();
        }

        protected override void OnUp(Point at)
        {
            var w = held;
            held = null;
            if (w != null)
            {
                int now = Clock();
                w.Press(false, now);
                var slider = w as SliderTile;
                if (slider != null)
                    slider.Release(now);
                if (w.Contains(at))
                {
                    w.AddDrop(at, now);
                    w.Click(at, now);
                }
                Point(Find(at));
            }
            Wake();
        }

        protected void Activate(Widget w)
        {
            int now = Clock();
            w.Press(true, now);
            w.Press(false, now);
            w.AddDrop(new PointF(w.Box.Left + w.Box.Width / 2, w.Box.Top + w.Box.Height / 2), now);
            w.Click(new PointF(w.Box.Left + 2, w.Box.Top + 2), now);
            Wake();
        }

        protected override void OnMenu(Point at)
        {
            var w = Find(at);
            if (w != null)
                OpenMenu(w, at);
        }

        protected void OpenMenu(Widget w, PointF at)
        {
            if (w.Menu == null)
                return;
            int now = Clock();
            w.Press(true, now);
            w.Press(false, now);
            w.AddDrop(at, now);
            w.Menu();
            Wake();
        }

        protected override void OnWheel(Point at, int steps)
        {
            if (Items.Any(w => w.Enabled && w.Box.Contains(at) && w.Nudge(steps, Clock())))
                Wake();
        } // a lista vem antes dos itens dela

        /// <summary>Um quadro. Devolve verdadeiro enquanto houver movimento.</summary>
        public virtual bool Frame()
        {
            if (!Visible)
                return false;
            int now = Clock();
            bool moving = shine.Moving(now) | Entering(now) | ItemsMoving(now);
            if (!moving && !dirty)
                return false;
            dirty = false;
            Render(now);
            moving |= ItemsMoving(now); // desenhar pode começar uma animação, como a troca do minuto
            dirty |= moving; // o último quadro sai com tudo parado
            if (inside && held == null)
                Point(Find(pointer)); // a lista pode ter andado sob o ponteiro
            return moving || dirty;
        }

        bool ItemsMoving(int now)
        {
            bool moving = false;
            foreach (var w in Items)
                moving |= w.Moving(now); // todos respondem: cada um encerra aqui a própria animação
            return moving;
        }

        protected virtual bool Entering(int now)
        {
            return false;
        }

        protected virtual double EnterOf(int index, int now)
        {
            return 1;
        }

        protected abstract void Render(int now);

        /// <summary>Desenha encolhido na direção de um ponto, para abrir e fechar. Em tamanho cheio, vai direto para a tela.</summary>
        protected void DrawStretched(int now, PointF origin, double sx, double sy, double fade)
        {
            if (sx == 1 && sy == 1)
            {
                from = to = null;
                DrawAll(Bits, Surface, now);
                Push((byte)Math.Round(255 * fade));
                return;
            }
            int size = Bounds.Width * Bounds.Height;
            if (from == null || from.Length != size)
            {
                from = new int[size];
                to = new int[size];
            }
            DrawAll(Bits, Surface, now);
            Flush();
            Marshal.Copy(Bits, from, 0, size);
            Stretch.Into(from, to, Bounds.Width, Bounds.Height, origin.X * (1 - sx), origin.Y * (1 - sy), sx, sy);
            Marshal.Copy(to, 0, Bits, size);
            Push((byte)Math.Round(255 * fade));
        }

        int[] from,
            to;

        protected void DrawAll(IntPtr bits, Bitmap surface, int now)
        {
            shine.Compose(Sheet, bits, now);
            using (var p = new Painter(Graphics.FromImage(surface), Kit, Em))
                for (int i = 0; i < Items.Count; i++)
                    Items[i].Paint(p, now, EnterOf(i, now));
        }
    }
}
