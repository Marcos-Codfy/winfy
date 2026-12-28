using System;
using System.Drawing;

namespace Winfy.Wheel.Domain
{
    /// <summary>Lugar de cada gota e qual delas está na direção do ponteiro. Medidas para tela em 100%.</summary>
    static class Bubbles
    {
        public const double Orbit = 138,
            Radius = 45,
            Hub = 69,
            Reach = 232; // Reach: até onde a roleta aceita o ponteiro
        const double Dead = 57; // no meio: nenhuma escolha

        public static PointF Center(int i, int count)
        {
            double a = (-90 + i * 360.0 / count) * Math.PI / 180;
            return new PointF((float)(Math.Cos(a) * Orbit), (float)(Math.Sin(a) * Orbit));
        }

        /// <summary>Gota na direção do ponteiro, ou -1 no meio (cancelar). Vale também além das gotas: dá para arrastar rápido, sem mirar.</summary>
        public static int At(double dx, double dy, int count)
        {
            double far = Math.Sqrt(dx * dx + dy * dy);
            if (count == 0 || far < Dead || far > Reach)
                return -1;
            double turn = Math.Atan2(dy, dx) / (2 * Math.PI) + .25;
            return (int)Math.Round((turn - Math.Floor(turn)) * count) % count;
        }

        /// <summary>Centro da roleta: onde está o ponteiro, puxado para dentro quando não cabe na tela.</summary>
        public static Point Fit(Point at, Rectangle screen, double k)
        {
            int r = (int)Math.Ceiling((Orbit + Radius + 14) * k);
            return new Point(Inside(at.X, screen.Left + r, screen.Right - r), Inside(at.Y, screen.Top + r, screen.Bottom - r));
        }

        static int Inside(int v, int low, int high)
        {
            return low > high ? (low + high) / 2 : Math.Min(high, Math.Max(low, v));
        }
    }
}
