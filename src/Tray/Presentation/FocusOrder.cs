using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Winfy.Tray.Presentation
{
    /// <summary>Para onde o foco vai com Tab e com as setas.</summary>
    static class FocusOrder
    {
        /// <summary>Itens que o teclado alcança: os habilitados que recebem clique, mesmo rolados para fora da vista.</summary>
        public static List<Widget> Able(IEnumerable<Widget> items)
        {
            return items.Where(w => w.Enabled && (w.Area != null ? w.Run != null || w is SliderTile : w.Contains(Middle(w)))).ToList();
        }

        public static PointF Middle(Widget w)
        {
            return new PointF(w.Box.Left + w.Box.Width / 2, w.Box.Top + w.Box.Height / 2);
        }

        /// <param name="at">Item com o foco, ou negativo.</param>
        /// <returns>Negativo se a tecla não muda o foco.</returns>
        public static int Next(List<Widget> list, int at, Keys key, bool back)
        {
            if (key == Keys.Tab)
                return (at + (back ? -1 : 1) + list.Count + (at < 0 && back ? 1 : 0)) % list.Count;
            return key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ? Toward(list, at, key) : -1;
        }

        // O item mais próximo naquela direção; sair da linha custa mais do que seguir por ela.
        static int Toward(List<Widget> list, int at, Keys key)
        {
            if (at < 0)
                return 0;
            var from = Middle(list[at]);
            double best = double.MaxValue;
            int found = at;
            for (int i = 0; i < list.Count; i++)
            {
                if (i == at)
                    continue;
                var to = Middle(list[i]);
                double dx = to.X - from.X,
                    dy = to.Y - from.Y;
                double ahead =
                    key == Keys.Left ? -dx
                    : key == Keys.Right ? dx
                    : key == Keys.Up ? -dy
                    : dy;
                double side = Math.Abs(key == Keys.Left || key == Keys.Right ? dy : dx);
                if (ahead > 4 && ahead + side * 2.5 < best)
                {
                    best = ahead + side * 2.5;
                    found = i;
                }
            }
            return found;
        }
    }
}
