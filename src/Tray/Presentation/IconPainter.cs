using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Desenha os ícones da bandeja: cada parte com a posição, o tamanho e a transparência do momento.</summary>
    static class IconPainter
    {
        /// <param name="cut">Cor do detalhe interno no estilo Cheio.</param>
        /// <param name="shown">Quanto cada parte aparece no estado atual.</param>
        /// <param name="ms">Tempo da animação, ou negativo com o ícone parado.</param>
        public static void Icon(
            this Painter p,
            string name,
            RectangleF box,
            int color,
            int cut,
            Func<string, double> shown,
            bool on,
            int ms,
            int battery,
            bool charging,
            double level = -1
        )
        {
            IconArt art;
            if (!p.Look.Icons.TryGetValue(name, out art))
                return;
            var saved = p.G.Save();
            float s = box.Height / 24f;
            p.G.TranslateTransform(box.Left + (box.Width - (float)art.Width * s) / 2, box.Top);
            p.G.ScaleTransform(s, s);
            foreach (var part in art.Parts)
            {
                var pose = IconMotion.At(name, part.Role, on, ms);
                if (level >= 0)
                {
                    var l = IconMotion.Level(name, part.Role, level);
                    pose.Angle += l.Angle;
                    pose.ScaleX *= l.ScaleX;
                    pose.ScaleY *= l.ScaleY;
                    pose.Opacity *= l.Opacity;
                }
                double alpha = pose.Opacity * (shown == null ? 1 : shown(part.Role));
                if (alpha <= .01)
                    continue;
                var state = p.G.Save();
                var path = p.Kit.Path(part.Path);
                Move(p.G, path.GetBounds(), pose);
                bool dot = part.Role == "dot";
                if (part.Kind == 'a' && (dot || p.Look.Fill != IconFill.Line))
                    using (var b = new SolidBrush(p.Of(color, alpha * (dot || p.Look.Fill == IconFill.Solid ? 1 : .42))))
                        p.G.FillPath(b, path);
                if (!dot)
                    using (
                        var pen = new Pen(p.Of(part.Kind == 'i' && p.Look.Fill == IconFill.Solid ? cut : color, alpha), 2)
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round,
                            LineJoin = LineJoin.Round,
                        }
                    )
                        p.G.DrawPath(pen, path);
                p.G.Restore(state);
            }
            if (name == "battery" && battery >= 0)
                Juice(p, color, IconMotion.At(name, "juice", on, ms), battery, charging);
            p.G.Restore(saved);
        }

        static void Juice(Painter p, int color, Pose pose, int percent, bool charging)
        {
            p.Fill(
                new RectangleF(4.7f, 9.2f, (float)(17.6 * Math.Max(4, percent) / 100 * pose.ScaleX), 5.6f),
                1.2f,
                color,
                charging ? .55 : 1
            );
            if (!charging)
                return;
            var bolt = p.Kit.Path("M14.500 5.500L9.500 12.700h3.600L12 18.500l5.400-7.600h-3.700z");
            using (var pen = new Pen(p.Of(p.Look.Light ? 0xFFFFFF : 0x120924, 1), 2.4f) { LineJoin = LineJoin.Round })
                p.G.DrawPath(pen, bolt);
            using (var b = new SolidBrush(p.Of(p.Look.Ink, 1)))
                p.G.FillPath(b, bolt);
        }

        static void Move(Graphics g, RectangleF b, Pose pose)
        {
            float x = b.Left + b.Width / 2,
                y = b.Top + b.Height / 2;
            g.TranslateTransform(x + (float)pose.X * 24, y + (float)pose.Y * 24);
            g.RotateTransform((float)pose.Angle);
            g.ScaleTransform((float)Math.Max(.01, pose.ScaleX), (float)Math.Max(.01, pose.ScaleY));
            g.TranslateTransform(-x, -y);
        }
    }
}
