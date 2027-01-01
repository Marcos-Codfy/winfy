using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Botão redondo com ícone e, se houver, uma informação curta embaixo, como a carga do fone.</summary>
    sealed class RoundTile : Widget
    {
        public Func<string> Badge;

        protected override void Draw(Painter p, int now)
        {
            double lit = on.At(now);
            int tone = p.Tone(Icon);
            DrawTile(p, now, lit, tone);
            string badge = Badge == null ? "" : Badge();
            float s = (badge == "" ? 1.65f : 1.35f) * p.Em;
            var place = Middle(Box, s, s);
            if (badge != "")
            {
                place.Offset(0, -.5f * p.Em);
                p.Text(
                    badge,
                    new RectangleF(Box.Left, place.Bottom, Box.Width, 1.1f * p.Em),
                    .82f,
                    true,
                    Side.Center,
                    1,
                    Contrast.Mix(p.Look.Ink, p.Look.OnInk, lit)
                );
            }
            DrawIcon(p, Icon, place, now, lit, true);
        }
    }

    /// <summary>Botão largo: ícone num círculo, nome e situação.</summary>
    sealed class WideTile : Widget
    {
        public Func<string> Detail,
            Face,
            Title; // Face e Title: ícone e nome que dependem do estado
        public bool Leads; // abre outra tela: ganha uma seta à direita

        protected override void Draw(Painter p, int now)
        {
            if (Face != null)
                Icon = Face();
            if (Title != null)
                Name = Title();
            double lit = on.At(now);
            float e = p.Em,
                orb = 2.7f * e,
                s = 1.6f * e;
            int tone = p.Tone(Icon);
            DrawTile(p, now, 0, tone);
            var circle = new RectangleF(Box.Left + .6f * e, Box.Top + (Box.Height - orb) / 2, orb, orb);
            p.Fill(circle, orb / 2, 0xFFFFFF, .12 * (1 - lit));
            p.Fill(circle, orb / 2, p.Look.On[tone], lit);
            DrawIcon(p, Icon, Middle(circle, s, s), now, lit, true);
            float left = circle.Right + .4f * e,
                w = Box.Right - left - (Leads ? 1.05f : .5f) * e;
            string detail = Detail == null ? "" : Detail();
            p.Text(Name, new RectangleF(left, Box.Top + Box.Height / 2 - 1.3f * e, w, 1.3f * e), 1, true, Side.Left, 1);
            p.Text(detail, new RectangleF(left, Box.Top + Box.Height / 2, w, 1.2f * e), .86f, false, Side.Left, 1);
            if (!Leads)
                return;
            float x = Box.Right - (.85f - .15f * (float)hover.At(now)) * e,
                y = Box.Top + Box.Height / 2,
                k = .28f * e;
            using (
                var pen = new Pen(p.Of(p.Look.Ink, 1), .15f * e)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round,
                }
            )
                p.G.DrawLines(pen, new[] { new PointF(x - k / 2, y - k), new PointF(x + k / 2, y), new PointF(x - k / 2, y + k) });
        }
    }

    /// <summary>Opção de uma lista, como os modos de projetar.</summary>
    sealed class RowTile : Widget
    {
        protected override void Draw(Painter p, int now)
        {
            double lit = on.At(now);
            float e = p.Em,
                s = 1.5f * e;
            int tone = p.Tone(Icon);
            DrawTile(p, now, 0, tone);
            var circle = new RectangleF(Box.Left + .5f * e, Box.Top + (Box.Height - 2.3f * e) / 2, 2.3f * e, 2.3f * e);
            p.Fill(circle, 1.15f * e, 0xFFFFFF, .12 * (1 - lit));
            p.Fill(circle, 1.15f * e, p.Look.On[tone], lit);
            DrawIcon(p, Icon, Middle(circle, s, s), now, lit, true);
            p.Text(
                Name,
                new RectangleF(circle.Right + .7f * e, Box.Top, Box.Right - circle.Right - 1.2f * e, Box.Height),
                1,
                true,
                Side.Left,
                1
            );
        }
    }

    /// <summary>Capa, título e artista do que está tocando.</summary>
    sealed class MediaTile : Widget, IDisposable
    {
        byte[] from;
        Image cover;
        readonly RollingText title = new RollingText(),
            artist = new RollingText();

        public override bool Contains(PointF p)
        {
            return false;
        } // quem recebe o clique são os três botões

        public override bool Moving(int now)
        {
            return base.Moving(now) | title.Moving(now) | artist.Moving(now) | (State().Playing && !Still && cover == null);
        }

        protected override void Draw(Painter p, int now)
        {
            var s = State();
            float e = p.Em;
            if (s.Cover != from)
            {
                from = s.Cover;
                if (cover != null)
                    cover.Dispose();
                cover = Load(s.Cover);
            }
            string text = s.HasMedia ? (s.Title == "" ? "Tocando agora" : s.Title) : "Nada tocando";
            p.Fill(Box, Radius, 0xFFFFFF, p.Look.Lift);
            var art = new RectangleF(Box.Left + .8f * e, Box.Top + .8f * e, 2.7f * e, 2.7f * e);
            using (var shape = Painter.Round(art, .7f * e))
                if (cover != null)
                {
                    float scale = Math.Max(art.Width / cover.Width, art.Height / cover.Height);
                    using (var b = new TextureBrush(cover, WrapMode.Clamp))
                    {
                        b.TranslateTransform(
                            art.Left + (art.Width - cover.Width * scale) / 2,
                            art.Top + (art.Height - cover.Height * scale) / 2
                        );
                        b.ScaleTransform(scale, scale);
                        p.G.FillPath(b, shape);
                    }
                }
                else
                {
                    using (var b = new LinearGradientBrush(art, p.Of(0x7b2cbf, 1), p.Of(0xff6b00, 1), 45f))
                        p.G.FillPath(b, shape);
                    for (int i = 0; i < 3; i++) // barrinhas que dançam só enquanto toca
                    {
                        float h = (float)(e * (s.Playing && !Still ? .7 + .5 * Math.Sin(now / 130.0 + i * 1.9) : .35));
                        p.Fill(
                            new RectangleF(
                                art.Left + art.Width / 2 + (i - 1) * .55f * e - .14f * e,
                                art.Top + (art.Height - h) / 2,
                                .28f * e,
                                h
                            ),
                            e,
                            0xFFFFFF,
                            1
                        );
                    }
                }
            float w = Box.Width - 1.5f * e,
                top = art.Bottom + .25f * e;
            title.Draw(p, text, new RectangleF(Box.Left + .8f * e, top, w, 1.35f * e), 1, true, Side.Left, now);
            artist.Draw(p, s.Artist, new RectangleF(Box.Left + .8f * e, top + 1.25f * e, w, 1.2f * e), .86f, false, Side.Left, now);
        }

        static Image Load(byte[] png)
        {
            if (png == null)
                return null;
            try
            {
                using (var ms = new MemoryStream(png))
                using (var i = Image.FromStream(ms))
                    return new Bitmap(i, new Size(96, Math.Max(1, 96 * i.Height / i.Width)));
            }
            catch (ArgumentException)
            {
                return null;
            } // capa em formato que o Windows não lê
        }

        public void Dispose()
        {
            if (cover != null)
                cover.Dispose();
            cover = null;
            from = null;
        }
    }
}
