using System;
using System.Drawing;
using System.Linq;
using Winfy.Taskbar.Domain;

namespace Winfy.Tests
{
    /// <summary>Lugar das ilhas na barra de tarefas.</summary>
    static class IslandTests
    {
        static readonly Rectangle Bar = new Rectangle(0, 0, 1920, 48),
            Start = new Rectangle(800, 0, 44, 48);
        const int Old = 5000,
            Fresh = 100;

        public static void Run(Action<string, bool> check)
        {
            var origin = new Point(0, 1032);
            var parts = new[] { new Rectangle(800, 1032, 320, 48), new Rectangle(1700, 1032, 220, 48) };

            var goal = IslandPlan.Goal(parts, origin, Bar, Start, true, Old, Old);
            check(
                "cada bloco vira uma ilha com folga",
                goal.Length == 2 && goal[0] == Rectangle.FromLTRB(792, 2, 1128, 46) && goal[1].Right == 1913
            );
            check("sem medida a barra fica inteira", IslandPlan.Goal(null, origin, Bar, Start, true, Old, Old) == null);
            goal = IslandPlan.Goal(parts, origin, Bar, new Rectangle(700, 0, 44, 48), true, Fresh, Fresh);
            check("ao centro, os dois lados andam igual", goal[0].Left == 692 && goal[0].Right == 1920 - 692);
            goal = IslandPlan.Goal(parts, origin, Bar, new Rectangle(100, 0, 44, 48), true, Fresh, Fresh);
            check("ilha central não invade a bandeja", goal[0].Right == goal[1].Left - 6);
            check(
                "à esquerda, medida que não chega mostra a barra inteira",
                IslandPlan.Goal(parts, origin, Bar, Start, false, Fresh, Old) == null
                    && IslandPlan.Goal(parts, origin, Bar, Start, false, Fresh, Fresh) != null
            );

            var full = IslandPlan.Around(new[] { new Rectangle(0, 0, 1695, 48), new Rectangle(1700, 0, 220, 48) }, Point.Empty, Bar);
            check("barra cheia: as ilhas não se encostam", full[0].Right < full[1].Left && full[0].Left == 7);
            var big = IslandPlan.Around(new[] { new Rectangle(1000, 0, 400, 96) }, Point.Empty, new Rectangle(0, 0, 3840, 96));
            check("em 200% as folgas dobram", big[0] == Rectangle.FromLTRB(984, 4, 1416, 92));

            Rectangle tray;
            goal = IslandPlan.Goal(parts, origin, Bar, Start, true, Old, Old);
            var left = IslandPlan.TakeTray(goal, Bar, out tray);
            check("a bandeja é a ilha da ponta direita", left.Length == 1 && tray == goal[1]);
            left = IslandPlan.TakeTray(goal.Take(1).ToArray(), Bar, out tray);
            check("com uma ilha só, nada sai", left.Length == 1 && tray.IsEmpty);
            left = IslandPlan.TakeTray(new[] { goal[0], new Rectangle(1200, 2, 100, 44) }, Bar, out tray);
            check("ilha longe da ponta não é a bandeja", left.Length == 2 && tray.IsEmpty);

            var track = new IslandTrack();
            track.Aim(goal, 1000, null);
            check("a primeira medida vale na hora", !track.Moving(1000) && track.At(1000, 48).SequenceEqual(goal));
            var wider = new[] { Rectangle.FromLTRB(770, 2, 1150, 46), goal[1] };
            track.Aim(wider, 2000, 25);
            var middle = track.At(2150, 48);
            check(
                "a ilha desliza até o lugar novo",
                track.Moving(2100) && middle[0].Left < 792 && middle[0].Left > 770 && middle[1] == goal[1]
            );
            check("e para nele", !track.Moving(2400) && track.At(2400, 48).SequenceEqual(wider));
            track.Aim(null, 3000, null);
            check("sem ilhas não sobra nada", track.At(3000, 48).Length == 0);
        }
    }
}
