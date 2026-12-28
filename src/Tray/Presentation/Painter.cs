using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    enum Side
    {
        Left,
        Center,
        Right,
    }

    /// <summary>Pincéis da bandeja: formas, textos e ícones com a aparência escolhida. "Em" é a unidade de tamanho, em pixels.</summary>
    sealed class Painter : IDisposable
    {
        public readonly Graphics G;
        public readonly TrayLook Look;
        public readonly float Em;
        public double Alpha = 1;
        readonly PaintKit kit;

        public Painter(Graphics g, PaintKit kit, float em)
        {
            G = g;
            Em = em;
            this.kit = kit;
            Look = kit.Look;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        /// <summary>Qual dos quatro tons o ícone usa. Arquivo de aparência antigo pode não ter o ícone.</summary>
        public int Tone(string icon)
        {
            IconArt a;
            return Look.Icons.TryGetValue(icon, out a) ? a.Tone : 3;
        }

        public Color Of(int rgb, double alpha)
        {
            return Color.FromArgb(
                (int)Math.Round(255 * Math.Max(0, Math.Min(1, alpha * Alpha))),
                rgb >> 16 & 255,
                rgb >> 8 & 255,
                rgb & 255
            );
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            if (d <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public void Fill(RectangleF r, float radius, int rgb, double alpha)
        {
            if (r.Width <= 0 || r.Height <= 0)
                return;
            using (var p = Round(r, radius))
            using (var b = new SolidBrush(Of(rgb, alpha)))
                G.FillPath(b, p);
        }

        public float Measure(string text, float size, bool strong)
        {
            return G.MeasureString(text, kit.Font(size * Em, strong), 4000, StringFormat.GenericTypographic).Width;
        }

        public void Text(string text, RectangleF box, float size, bool strong, Side side, double alpha, int? color = null)
        {
            using (
                var f = new StringFormat(StringFormat.GenericTypographic)
                {
                    Trimming = StringTrimming.EllipsisCharacter,
                    LineAlignment = StringAlignment.Center,
                    Alignment =
                        side == Side.Left ? StringAlignment.Near
                        : side == Side.Right ? StringAlignment.Far
                        : StringAlignment.Center,
                }
            )
            using (var b = new SolidBrush(Of(color ?? Look.Ink, alpha)))
            {
                f.FormatFlags = f.FormatFlags & ~StringFormatFlags.LineLimit | StringFormatFlags.NoWrap;
                G.DrawString(text, kit.Font(size * Em, strong), b, box, f);
            }
        }

        /// <summary>Texto em várias linhas, centralizado na altura.</summary>
        public void Wrapped(string text, RectangleF box, float size, Side side)
        {
            using (
                var f = new StringFormat(StringFormat.GenericTypographic)
                {
                    Trimming = StringTrimming.EllipsisWord,
                    LineAlignment = StringAlignment.Center,
                    Alignment = side == Side.Left ? StringAlignment.Near : StringAlignment.Center,
                }
            )
            using (var b = new SolidBrush(Of(Look.Ink, 1)))
                G.DrawString(text, kit.Font(size * Em, false), b, box, f);
        }

        /// <param name="tint">Cor para imagens de uma cor só; nulo mantém as cores da imagem.</param>
        public void Picture(Image image, RectangleF box, int? tint)
        {
            float r = tint.HasValue ? (tint.Value >> 16 & 255) / 255f : 0,
                g = tint.HasValue ? (tint.Value >> 8 & 255) / 255f : 0,
                b = tint.HasValue ? (tint.Value & 255) / 255f : 0,
                keep = tint.HasValue ? 0 : 1;
            using (var a = new ImageAttributes())
            {
                a.SetColorMatrix(
                    new ColorMatrix(
                        new[]
                        {
                            new[] { keep, 0, 0, 0, 0 },
                            new[] { 0, keep, 0, 0, 0 },
                            new[] { 0, 0, keep, 0, 0 },
                            new[] { 0, 0, 0, (float)Alpha, 0 },
                            new[] { r, g, b, 0, 1 },
                        }
                    )
                );
                a.SetWrapMode(WrapMode.TileFlipXY);
                var mode = G.InterpolationMode;
                G.InterpolationMode = InterpolationMode.HighQualityBicubic;
                G.DrawImage(
                    image,
                    new[] { box.Location, new PointF(box.Right, box.Top), new PointF(box.Left, box.Bottom) },
                    new RectangleF(0, 0, image.Width, image.Height),
                    GraphicsUnit.Pixel,
                    a
                );
                G.InterpolationMode = mode;
            }
        }

        /// <param name="cut">Cor do detalhe interno no estilo Cheio.</param>
        /// <param name="shown">Quanto cada parte aparece no estado atual.</param>
        /// <param name="ms">Tempo da animação, ou negativo com o ícone parado.</param>
        public void Icon(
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
            if (!Look.Icons.TryGetValue(name, out art))
                return;
            var saved = G.Save();
            float s = box.Height / 24f;
            G.TranslateTransform(box.Left + (box.Width - (float)art.Width * s) / 2, box.Top);
            G.ScaleTransform(s, s);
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
                var state = G.Save();
                var path = kit.Path(part.Path);
                Move(path.GetBounds(), pose);
                bool dot = part.Role == "dot";
                if (part.Kind == 'a' && (dot || Look.Fill != IconFill.Line))
                    using (var b = new SolidBrush(Of(color, alpha * (dot || Look.Fill == IconFill.Solid ? 1 : .42))))
                        G.FillPath(b, path);
                if (!dot)
                    using (
                        var pen = new Pen(Of(part.Kind == 'i' && Look.Fill == IconFill.Solid ? cut : color, alpha), 2)
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round,
                            LineJoin = LineJoin.Round,
                        }
                    )
                        G.DrawPath(pen, path);
                G.Restore(state);
            }
            if (name == "battery" && battery >= 0)
                Juice(color, IconMotion.At(name, "juice", on, ms), battery, charging);
            G.Restore(saved);
        }

        void Juice(int color, Pose pose, int percent, bool charging)
        {
            Fill(
                new RectangleF(4.7f, 9.2f, (float)(17.6 * Math.Max(4, percent) / 100 * pose.ScaleX), 5.6f),
                1.2f,
                color,
                charging ? .55 : 1
            );
            if (!charging)
                return;
            var bolt = kit.Path("M14.500 5.500L9.500 12.700h3.600L12 18.500l5.400-7.600h-3.700z");
            using (var pen = new Pen(Of(Look.Light ? 0xFFFFFF : 0x120924, 1), 2.4f) { LineJoin = LineJoin.Round })
                G.DrawPath(pen, bolt);
            using (var b = new SolidBrush(Of(Look.Ink, 1)))
                G.FillPath(b, bolt);
        }

        void Move(RectangleF b, Pose p)
        {
            float x = b.Left + b.Width / 2,
                y = b.Top + b.Height / 2;
            G.TranslateTransform(x + (float)p.X * 24, y + (float)p.Y * 24);
            G.RotateTransform((float)p.Angle);
            G.ScaleTransform((float)Math.Max(.01, p.ScaleX), (float)Math.Max(.01, p.ScaleY));
            G.TranslateTransform(-x, -y);
        }

        public void Dispose()
        {
            G.Dispose();
        }
    }

    /// <summary>Fontes e desenhos prontos, guardados enquanto a aparência não muda.</summary>
    sealed class PaintKit : IDisposable
    {
        public readonly TrayLook Look;
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        readonly Dictionary<string, GraphicsPath> paths = new Dictionary<string, GraphicsPath>();

        public PaintKit(TrayLook look)
        {
            Look = look;
        }

        public Font Font(float px, bool strong)
        {
            string key = px + "|" + strong;
            Font f;
            if (!fonts.TryGetValue(key, out f))
                fonts[key] = f = new Font(strong ? "Segoe UI Semibold" : "Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
            return f;
        }

        public GraphicsPath Path(string data)
        {
            GraphicsPath p;
            if (!paths.TryGetValue(data, out p))
                paths[data] = p = VectorPath.Parse(data);
            return p;
        }

        public void Dispose()
        {
            foreach (var f in fonts.Values)
                f.Dispose();
            foreach (var p in paths.Values)
                p.Dispose();
        }
    }
}
