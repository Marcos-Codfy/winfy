using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Linha de texto que troca como um contador: o antigo sai enquanto o novo entra, e a linha nunca fica vazia. Em horas, todo
    /// algarismo ocupa o mesmo espaço: nada muda de lugar e só rola o que mudou.
    /// </summary>
    sealed class RollingText
    {
        const int Length = 420;
        string text = "",
            before = "";
        int began;
        bool rolling;

        public bool Moving(int now)
        {
            if (rolling && now - began >= Length)
                rolling = false;
            return rolling;
        }

        public void Draw(Painter p, string now, RectangleF box, float size, bool strong, Side side, int time)
        {
            if (now != text)
            {
                before = text;
                text = now;
                rolling = before != "" && now != "" && !Widget.Still;
                began = time;
            }
            float gone = Moving(time) ? (float)Ease.Out.At((time - began) / (double)Length) : 1;
            if (!IsTime(now))
            {
                Piece(p, before, now, box, size, strong, side, gone);
                return;
            }
            bool same = IsTime(before) && before.Length == now.Length;
            float digit = p.Measure("0", size, strong),
                colon = p.Measure(":", size, strong) + .1f * p.Em,
                wide = now.Sum(c => c == ':' ? colon : digit),
                x = side == Side.Left ? box.Left
                : side == Side.Right ? box.Right - wide
                : box.Left + (box.Width - wide) / 2;
            for (int i = 0; i < now.Length; i++)
            {
                float w = now[i] == ':' ? colon : digit;
                string old = same ? before[i].ToString() : "",
                    fresh = now[i].ToString();
                Piece(p, old, fresh, new RectangleF(x - 2, box.Top, w + 4, box.Height), size, strong, Side.Center, old == fresh ? 1 : gone);
                x += w;
            }
        }

        static bool IsTime(string s)
        {
            return s.Contains(":") && s.All(c => c == ':' || c >= '0' && c <= '9');
        }

        /// <param name="gone">Parte da troca que já passou, de 0 a 1.</param>
        static void Piece(Painter p, string old, string fresh, RectangleF box, float size, bool strong, Side side, float gone)
        {
            if (gone >= 1)
            {
                p.Text(fresh, box, size, strong, side, 1);
                return;
            }
            var saved = p.G.Save();
            p.G.SetClip(box, CombineMode.Intersect);
            p.Text(old, Moved(box, -box.Height * gone), size, strong, side, 1);
            p.Text(fresh, Moved(box, box.Height * (1 - gone)), size, strong, side, 1);
            p.G.Restore(saved);
        }

        static RectangleF Moved(RectangleF box, float down)
        {
            box.Offset(0, down);
            return box;
        }
    }
}
