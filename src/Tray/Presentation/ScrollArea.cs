using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Lugar de um item na lista, em "em": deslocamento à esquerda, largura e altura. "Beside" fica na mesma linha do anterior.</summary>
    struct Slot
    {
        public Widget Item;
        public float Left,
            Wide,
            High;
        public bool Beside;
    }

    /// <summary>
    /// Lista que rola. Fica antes dos itens dela no painel: ao ser desenhada, põe cada um no lugar.
    /// Item que muda de posição desliza até a nova.
    /// </summary>
    sealed class ScrollArea : Widget
    {
        const float Between = .35f;

        sealed class Seat
        {
            public Widget Item;
            public float Left;
            public Glide Top;
        }

        readonly List<Seat> seats = new List<Seat>();
        Glide offset = new Glide(0);
        float total,
            em = 12;

        public override bool Contains(PointF p)
        {
            return false;
        }

        float Spread
        {
            get { return Math.Max(0, total - Box.Height); }
        }

        public void Fill(IEnumerable<Slot> slots, float em, int now)
        {
            this.em = em;
            var old = seats.ToDictionary(s => s.Item);
            seats.Clear();
            float y = 0,
                line = 0;
            bool first = true;
            foreach (var s in slots)
            {
                if (!s.Beside)
                {
                    y = first ? 0 : line;
                    line = y + (s.High + Between) * em;
                }
                first = false;
                Seat seat;
                if (old.TryGetValue(s.Item, out seat))
                    seat.Top.Go(y, now, Motion(260), Ease.Out);
                else
                {
                    seat = new Seat { Item = s.Item, Top = new Glide(y) };
                    s.Item.Area = this;
                }
                seat.Left = s.Left * em;
                seats.Add(seat);
                s.Item.Box = new RectangleF(0, 0, s.Wide * em, s.High * em);
            }
            total = Math.Max(0, line - Between * em);
            if (offset.Target > Spread)
                offset.Go(Spread, now, Motion(220), Ease.Out);
            Arrange(now);
        }

        void Arrange(int now)
        {
            float up = (float)offset.At(now);
            foreach (var s in seats)
                s.Item.Box = new RectangleF(new PointF(Box.Left + s.Left, Box.Top + (float)s.Top.At(now) - up), s.Item.Box.Size);
        }

        public override bool Nudge(int steps, int now)
        {
            if (Spread <= 0)
                return false;
            offset.Go(Math.Max(0, Math.Min(Spread, offset.Target - steps * 5 * em)), now, Motion(240), Ease.Out);
            return true;
        }

        /// <summary>Rola o necessário para o item aparecer inteiro.</summary>
        public void Reveal(Widget item, int now)
        {
            var s = seats.FirstOrDefault(x => x.Item == item);
            if (s == null)
                return;
            double top = s.Top.Target,
                bottom = top + item.Box.Height,
                at = offset.Target;
            if (top < at)
                at = top;
            else if (bottom > at + Box.Height)
                at = bottom - Box.Height;
            offset.Go(Math.Max(0, Math.Min(Spread, at)), now, Motion(240), Ease.Out);
        }

        public override bool Moving(int now)
        {
            return offset.Moving(now) | seats.Any(s => s.Top.Moving(now));
        }

        protected override void Draw(Painter p, int now)
        {
            Arrange(now);
            if (Spread <= 0)
                return;
            float high = Math.Max(2 * em, Box.Height * Box.Height / total),
                y = Box.Top + (Box.Height - high) * (float)(offset.At(now) / Spread);
            p.Fill(new RectangleF(Box.Right + .28f * em, y, .26f * em, high), em, p.Look.Ink, .55);
        }
    }
}
