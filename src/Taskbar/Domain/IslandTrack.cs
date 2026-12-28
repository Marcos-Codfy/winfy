using System;
using System.Drawing;
using System.Linq;

namespace Winfy.Taskbar.Domain
{
    /// <summary>Leva as pontas de cada ilha do lugar atual até o novo.</summary>
    sealed class IslandTrack
    {
        Slide[] edges = new Slide[0]; // esquerda e direita de cada ilha

        public bool Moving(int now)
        {
            return edges.Any(e => e.Moving(now));
        }

        /// <param name="wait">Espera antes de a primeira ilha acompanhar os botões; nulo quando eles não se moveram agora.</param>
        public void Aim(Rectangle[] goal, int now, int? wait)
        {
            if (goal == null)
            {
                edges = new Slide[0];
                return;
            }
            if (edges.Length != goal.Length * 2)
            {
                edges = goal.SelectMany(r => new[] { new Slide(r.Left), new Slide(r.Right) }).ToArray();
                return;
            }
            for (int i = 0; i < goal.Length; i++)
            {
                bool wider = goal[i].Left < edges[2 * i].Target || goal[i].Right > edges[2 * i + 1].Target;
                int delay =
                    i == 0 && wait != null ? wait.Value
                    : wider ? 0
                    : 120;
                edges[2 * i].Go(goal[i].Left, now, delay);
                edges[2 * i + 1].Go(goal[i].Right, now, delay);
            }
        }

        /// <summary>As ilhas neste instante, em uma barra desta altura.</summary>
        public Rectangle[] At(int now, int height)
        {
            int margin = (int)Math.Round(2 * height / 48f);
            var next = new Rectangle[edges.Length / 2];
            for (int i = 0; i < next.Length; i++)
                next[i] = Rectangle.FromLTRB(
                    (int)Math.Round(edges[2 * i].At(now)),
                    margin,
                    (int)Math.Round(edges[2 * i + 1].At(now)),
                    height - margin
                );
            return next;
        }
    }
}
