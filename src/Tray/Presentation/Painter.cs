using System;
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
        public readonly PaintKit Kit;

        public Painter(Graphics g, PaintKit kit, float em)
        {
            G = g;
            Em = em;
            Kit = kit;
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
            return G.MeasureString(text, Kit.Font(size * Em, strong), 4000, StringFormat.GenericTypographic).Width;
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
                G.DrawString(text, Kit.Font(size * Em, strong), b, box, f);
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
                G.DrawString(text, Kit.Font(size * Em, false), b, box, f);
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

        public void Dispose()
        {
            G.Dispose();
        }
    }
}
