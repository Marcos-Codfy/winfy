using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Winfy.Taskbar.Domain
{
    /// <summary>Onde cada ilha deve ficar, a partir da medida dos botões. As medidas são proporcionais à altura da barra (48 em 100%).</summary>
    static class IslandPlan
    {
        /// <summary>Tempo até os botões pararem e a posição informada pelo Windows ser confiável.</summary>
        public const int Settled = 560;

        /// <param name="button">Botão Iniciar, em relação à barra.</param>
        /// <param name="age">Quanto depois do último movimento os blocos foram medidos.</param>
        /// <param name="waiting">Há quanto tempo os botões se moveram.</param>
        /// <returns>Nulo: barra inteira.</returns>
        public static Rectangle[] Goal(
            Rectangle[] parts,
            Point origin,
            Rectangle area,
            Rectangle button,
            bool centered,
            int age,
            int waiting
        )
        {
            if (parts == null)
                return null;
            var goal = Around(parts, origin, area);
            if (age >= Settled - 60)
                return goal;
            float k = area.Height / 48f;
            int pad = (int)(8 * k),
                edge = (int)(7 * k);
            if (centered && !button.IsEmpty)
            {
                // Com a barra ao centro dá para saber o tamanho final na hora: os dois lados andam igual.
                int left = Math.Max(edge, button.Left - pad);
                goal[0] = Rectangle.FromLTRB(left, goal[0].Top, area.Width - left, goal[0].Bottom);
                if (goal.Length > 1 && goal[0].Right > goal[1].Left - 6)
                    goal[0].Width = goal[1].Left - 6 - goal[0].Left;
                return goal;
            }
            // Os botões andaram e a medida nova não veio: melhor a barra inteira do que esconder algum.
            return waiting > Settled + 600 ? null : goal;
        }

        /// <summary>Separa a ilha da bandeja, quando ela existe. Na dúvida, a original fica.</summary>
        /// <param name="tray">Lugar da bandeja, em relação à barra, ou vazio.</param>
        public static Rectangle[] TakeTray(Rectangle[] goal, Rectangle area, out Rectangle tray)
        {
            tray = Rectangle.Empty;
            // Só a última ilha, encostada na ponta direita, é a bandeja.
            if (goal == null || goal.Length < 2 || goal[goal.Length - 1].Right < area.Width - 40 * area.Height / 48f)
                return goal;
            tray = goal[goal.Length - 1];
            return goal.Take(goal.Length - 1).ToArray();
        }

        /// <summary>Blocos medidos na tela viram ilhas, com folga em volta dos ícones.</summary>
        public static Rectangle[] Around(Rectangle[] parts, Point origin, Rectangle area)
        {
            float k = area.Height / 48f;
            int pad = (int)(8 * k),
                edge = (int)(7 * k),
                top = (int)Math.Round(2 * k),
                gap = (int)(6 * k);
            var list = new List<Rectangle>();
            foreach (var p in parts)
            {
                int left = Math.Max(p.Left - origin.X - pad, edge),
                    right = Math.Min(p.Right - origin.X + pad, area.Width - edge);
                if (list.Count > 0 && left < list[list.Count - 1].Right + gap) // barra cheia: a ilha anterior cede espaço
                {
                    var last = list[list.Count - 1];
                    list[list.Count - 1] = Rectangle.FromLTRB(last.Left, last.Top, Math.Max(last.Left + 1, left - gap), last.Bottom);
                }
                if (right > left)
                    list.Add(Rectangle.FromLTRB(left, top, right, area.Height - top));
            }
            return list.ToArray();
        }
    }
}
