using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Presentation
{
    /// <summary>As gotas em volta do meio, em coordenadas da janela, e qual delas está escolhida.</summary>
    sealed class WheelFace
    {
        readonly Backdrop back = new Backdrop();
        readonly Hub hub = new Hub();
        WheelItem[] items = new WheelItem[0];
        Bubble[] bubbles = new Bubble[0];
        string[] idle = new string[3];

        /// <summary>Gota escolhida, ou -1.</summary>
        public int Index { get; private set; }
        public int Count
        {
            get { return items.Length; }
        }

        public WheelFace()
        {
            Index = -1;
            hub.Lines = Center;
        }

        public void Clear()
        {
            items = new WheelItem[0];
        }

        /// <param name="words">O que o meio diz sem nada escolhido.</param>
        /// <param name="middle">Distância da borda da janela ao meio.</param>
        public void Lay(WheelItem[] list, string[] words, int middle, float scale)
        {
            items = list;
            idle = words;
            Index = -1;
            Func<PointF, double, Rectangle> disc = (c, size) =>
            {
                int d = (int)Math.Round(size * scale);
                return new Rectangle((int)Math.Round(middle + c.X * scale) - d, (int)Math.Round(middle + c.Y * scale) - d, 2 * d, 2 * d);
            };
            bubbles = items
                .Select(
                    (it, i) =>
                        new Bubble
                        {
                            Item = it,
                            Icon = it.Icon,
                            Box = disc(Bubbles.Center(i, items.Length), Bubbles.Radius),
                            Radius = (float)(Bubbles.Radius * scale),
                            IsOn = () => Index == i,
                        }
                )
                .ToArray();
            hub.Box = disc(PointF.Empty, Bubbles.Hub);
            hub.Radius = (float)(Bubbles.Hub * scale);
            back.Box = new RectangleF(0, 0, 2 * middle, 2 * middle);
        }

        /// <summary>Do fundo para a frente.</summary>
        public IEnumerable<Widget> Widgets
        {
            get
            {
                return new Widget[] { back }
                    .Concat(bubbles)
                    .Concat(new Widget[] { hub });
            }
        }

        /// <summary>Onde vai vidro.</summary>
        public Rectangle[] Panes
        {
            get { return bubbles.Select(b => Rectangle.Round(b.Box)).Concat(new[] { Rectangle.Round(hub.Box) }).ToArray(); }
        }

        string[] Center()
        {
            if (Index < 0 || Index >= items.Length)
                return idle;
            var it = items[Index];
            return new[] { it.Name, it.Note(), it.Tag };
        }

        /// <returns>Verdadeiro se a escolha mudou.</returns>
        public bool Select(int i, int now)
        {
            if (i == Index)
                return false;
            if (Index >= 0)
                bubbles[Index].Hover(false, now);
            Index = i;
            if (i >= 0)
                bubbles[i].Hover(true, now);
            return true;
        }

        public void Press(bool down, int now)
        {
            if (Index >= 0)
                bubbles[Index].Press(down, now);
        }

        /// <summary>Gota seguinte pelo teclado ou pela roda do mouse, dando a volta.</summary>
        public int Next(int by)
        {
            if (Index < 0)
                return by > 0 ? 0 : Count - 1;
            return ((Index + by) % Count + Count) % Count;
        }
    }
}
