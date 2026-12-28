using System;

namespace Winfy.Tray.Domain
{
    /// <summary>Geometria do vidro: retângulo arredondado e quanto a borda entorta o que está atrás.</summary>
    static class GlassLens
    {
        /// <summary>Distância até a borda, negativa por dentro; nx e ny apontam para fora.</summary>
        public static double Distance(double x, double y, double w, double h, double r, out double nx, out double ny)
        {
            double px = x - w / 2,
                py = y - h / 2,
                qx = Math.Abs(px) - w / 2 + r,
                qy = Math.Abs(py) - h / 2 + r;
            double mx = Math.Max(qx, 0),
                my = Math.Max(qy, 0),
                length = Math.Sqrt(mx * mx + my * my);
            nx = ny = 0;
            if (length > 0)
            {
                nx = mx / length * Math.Sign(px);
                ny = my / length * Math.Sign(py);
            }
            else if (qx > qy)
                nx = Math.Sign(px);
            else
                ny = Math.Sign(py);
            return length > 0 ? length - r : Math.Max(qx, qy) - r;
        }

        /// <summary>Deslocamento em pixels: zero no miolo, máximo na borda.</summary>
        public static double Bend(double distance, double depth, double strength)
        {
            double t = Math.Max(0, Math.Min(1, 1 + distance / depth));
            return t * t * (3 - 2 * t) * strength / 2;
        }

        public static double Cover(double distance)
        {
            return Math.Max(0, Math.Min(1, .5 - distance));
        }

        /// <summary>Recuo de uma linha na forma de pílula. Um pixel a mais, para a barra do Windows nunca aparecer por fora do vidro.</summary>
        public static int PillIndent(int height, int row)
        {
            double radius = height / 2.0,
                dy = Math.Abs(row + .5 - radius) + .5;
            return (int)Math.Ceiling(radius - Math.Sqrt(Math.Max(0, radius * radius - dy * dy))) + 1;
        }

        /// <summary>Passadas de média que imitam um desfoque gaussiano.</summary>
        public static int BlurRadius(double sigma)
        {
            return (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2);
        }
    }
}
