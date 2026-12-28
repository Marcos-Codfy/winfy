using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Winfy.Tray.Presentation
{
    /// <summary>Lê o caminho de um desenho SVG: M L H V C S A Z, maiúsculas ou minúsculas.</summary>
    static class VectorPath
    {
        static readonly Regex Token = new Regex(@"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)", RegexOptions.CultureInvariant);

        public static GraphicsPath Parse(string text)
        {
            var path = new GraphicsPath(FillMode.Winding);
            var t = new List<string>();
            foreach (Match m in Token.Matches(text))
                t.Add(m.Value);
            int i = 0;
            char cmd = ' ';
            double x = 0,
                y = 0,
                sx = 0,
                sy = 0,
                cx = 0,
                cy = 0;
            Func<double> n = () => double.Parse(t[i++], CultureInfo.InvariantCulture);
            while (i < t.Count)
            {
                if (char.IsLetter(t[i][0]))
                    cmd = t[i++][0];
                bool rel = char.IsLower(cmd);
                double ox = rel ? x : 0,
                    oy = rel ? y : 0,
                    px = x,
                    py = y;
                char up = char.ToUpperInvariant(cmd);
                if (up == 'Z')
                {
                    path.CloseFigure();
                    x = sx;
                    y = sy;
                    cx = x;
                    cy = y;
                    continue;
                }
                if (up == 'M')
                {
                    x = ox + n();
                    y = oy + n();
                    sx = x;
                    sy = y;
                    path.StartFigure();
                    cmd = rel ? 'l' : 'L';
                }
                else if (up == 'L')
                {
                    x = ox + n();
                    y = oy + n();
                    path.AddLine((float)px, (float)py, (float)x, (float)y);
                }
                else if (up == 'H')
                {
                    x = ox + n();
                    path.AddLine((float)px, (float)py, (float)x, (float)y);
                }
                else if (up == 'V')
                {
                    y = oy + n();
                    path.AddLine((float)px, (float)py, (float)x, (float)y);
                }
                else if (up == 'C' || up == 'S')
                {
                    double ax = 2 * x - cx,
                        ay = 2 * y - cy;
                    if (up == 'C')
                    {
                        ax = ox + n();
                        ay = oy + n();
                    }
                    cx = ox + n();
                    cy = oy + n();
                    x = ox + n();
                    y = oy + n();
                    path.AddBezier((float)px, (float)py, (float)ax, (float)ay, (float)cx, (float)cy, (float)x, (float)y);
                    continue;
                }
                else if (up == 'A')
                {
                    double rx = n(),
                        ry = n(),
                        turn = n();
                    bool large = n() != 0,
                        sweep = n() != 0;
                    x = ox + n();
                    y = oy + n();
                    Arc(path, px, py, rx, ry, turn, large, sweep, x, y);
                }
                else
                    throw new FormatException("Comando de desenho desconhecido: " + cmd);
                cx = x;
                cy = y;
            }
            return path;
        }

        // Arco pelas pontas -> centro e ângulos (nota de implementação do SVG), em trechos de até 90 graus.
        static void Arc(
            GraphicsPath path,
            double x1,
            double y1,
            double rx,
            double ry,
            double turn,
            bool large,
            bool sweep,
            double x2,
            double y2
        )
        {
            if (rx == 0 || ry == 0 || x1 == x2 && y1 == y2)
            {
                path.AddLine((float)x1, (float)y1, (float)x2, (float)y2);
                return;
            }
            double a = turn * Math.PI / 180,
                cos = Math.Cos(a),
                sin = Math.Sin(a),
                dx = (x1 - x2) / 2,
                dy = (y1 - y2) / 2;
            double u = cos * dx + sin * dy,
                v = -sin * dx + cos * dy,
                big = u * u / (rx * rx) + v * v / (ry * ry);
            if (big > 1)
            {
                rx *= Math.Sqrt(big);
                ry *= Math.Sqrt(big);
            }
            double down = rx * rx * v * v + ry * ry * u * u,
                k = Math.Sqrt(Math.Max(0, (rx * rx * ry * ry - down) / down)) * (large == sweep ? -1 : 1);
            double cu = k * rx * v / ry,
                cv = -k * ry * u / rx,
                mx = cos * cu - sin * cv + (x1 + x2) / 2,
                my = sin * cu + cos * cv + (y1 + y2) / 2;
            double from = Math.Atan2((v - cv) / ry, (u - cu) / rx),
                span = Math.Atan2((-v - cv) / ry, (-u - cu) / rx) - from;
            if (sweep && span < 0)
                span += 2 * Math.PI;
            if (!sweep && span > 0)
                span -= 2 * Math.PI;
            int parts = Math.Max(1, (int)Math.Ceiling(Math.Abs(span) / (Math.PI / 2) - 1e-9));
            double step = span / parts,
                h = 4.0 / 3 * Math.Tan(step / 4);
            Func<double, double, PointF> at = (p, q) =>
                new PointF((float)(mx + cos * rx * p - sin * ry * q), (float)(my + sin * rx * p + cos * ry * q));
            for (int i = 0; i < parts; i++)
            {
                double b = from + i * step,
                    e = b + step,
                    cb = Math.Cos(b),
                    sb = Math.Sin(b),
                    ce = Math.Cos(e),
                    se = Math.Sin(e);
                path.AddBezier(at(cb, sb), at(cb - h * sb, sb + h * cb), at(ce + h * se, se - h * ce), at(ce, se));
            }
        }
    }
}
