using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Tray.Presentation
{
    /// <summary>A ilha da bandeja: seta, idioma, rede com som e bateria, e o relógio.</summary>
    sealed class TrayWindow : GlassWindow
    {
        readonly Func<TrayState> state;
        readonly Action<int> scroll;
        readonly Segment hidden,
            language,
            status,
            clock;
        Rectangle place,
            screen;
        int[] behind;
        string laid = "";

        public Segment Hidden
        {
            get { return hidden; }
        }
        public Segment Language
        {
            get { return language; }
        }
        public Segment Status
        {
            get { return status; }
        }
        public Segment ClockPart
        {
            get { return clock; }
        }

        /// <summary>Relógio da pessoa; trocável nos testes.</summary>
        public Func<DateTime> Today = () => DateTime.Now;

        public TrayWindow(PaintKit kit, Func<int> now, Action wake, Func<TrayState> state, Action<int> scroll)
            : base("Winfy Bandeja", false, kit, now, wake)
        {
            this.state = state;
            this.scroll = scroll;
            hidden = Part("Ícones ocultos", new[] { "chevron" }, (s, p, t) =>
            {
                float e = Em,
                    side = 1.4f * e;
                var saved = p.G.Save();
                float x = s.Box.Left + s.Box.Width / 2,
                    y = s.Box.Top + s.Box.Height / 2;
                p.G.TranslateTransform(x, y);
                p.G.RotateTransform((float)s.Turn.At(t));
                p.G.TranslateTransform(-x, -y);
                s.IconAt(p, "chevron", new RectangleF(x - side / 2, y - side / 2, side, side), t);
                p.G.Restore(saved);
            });
            language = Part("Idioma do teclado", new[] { "language" }, (s, p, t) =>
            {
                var l = Lines(s.Box);
                s.Rolling(p, state().Language, l[0], Side.Center, t);
                p.Text(state().Layout, l[1], .94f, false, Side.Center, 1);
            });
            status = Part("Rede, som e bateria", new[] { "wifi", "phone", "screen", "sound", "battery" }, DrawStatus);
            clock = Part("Data e hora", new string[0], (s, p, t) =>
            {
                var l = Lines(RectangleF.Inflate(s.Box, -.6f * Em, 0));
                var d = Today();
                s.Rolling(p, d.ToString("HH:mm"), l[0], Side.Right, t);
                p.Text(d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), l[1], .94f, false, Side.Right, 1);
            });
        }

        Segment Part(string name, string[] holds, Action<Segment, Painter, int> draw)
        {
            var s = new Segment
            {
                Name = name,
                Holds = holds,
                Content = draw,
                State = state,
            };
            Items.Add(s);
            return s;
        }

        RectangleF[] Lines(RectangleF b)
        {
            float h = 1.28f * Em,
                y = b.Top + b.Height / 2 - h;
            return new[] { new RectangleF(b.Left, y, b.Width, h), new RectangleF(b.Left, y + h, b.Width, h) };
        }

        void DrawStatus(Segment s, Painter p, int now)
        {
            float e = Em,
                i = 1.4f * e,
                y = s.Box.Top + (s.Box.Height - i) / 2,
                x = s.Box.Left + .7f * e;
            s.IconAt(p, NetLinks.Icon(state().Link), new RectangleF(x, y, i, i), now);
            x += i + .85f * e;
            s.IconAt(p, "sound", new RectangleF(x, y, i, i), now);
            x += i + .85f * e;
            if (state().Battery < 0)
                return;
            s.IconAt(p, "battery", new RectangleF(x, y, 1.75f * e, i), now);
            x += 1.75f * e + .4f * e;
            p.Text(state().Battery + "%", new RectangleF(x, s.Box.Top, s.Box.Right - x, s.Box.Height), 1, true, Side.Left, 1);
        }

        protected override void OnWheel(Point at, int steps)
        {
            if (status.Contains(at))
                scroll(steps);
            else
                base.OnWheel(at, steps);
        }

        /// <summary>Lugar que a bandeja original ocupa na tela. A nossa encosta no mesmo lado direito.</summary>
        public void Place(Rectangle tray, Rectangle monitor)
        {
            if (tray == place && monitor == screen)
                return;
            place = tray;
            screen = monitor;
            K = (tray.Height + 4) / 48f;
            Em = 12 * K;
            laid = "";
            Arrange();
        }

        /// <summary>Recalcula larguras. Só mexe na janela se algo mudou de tamanho.</summary>
        public void Arrange()
        {
            if (place.IsEmpty)
                return;
            var s = state();
            float e = Em;
            float word,
                percent,
                date;
            using (var probe = new Bitmap(1, 1))
            using (var p = new Painter(Graphics.FromImage(probe), Kit, e))
            {
                word = Math.Max(p.Measure(s.Language, 1, true), p.Measure(s.Layout, .94f, false));
                percent = s.Battery < 0 ? 0 : p.Measure("100%", 1, true);
                date = Math.Max(p.Measure("00:00", 1, true), p.Measure("00/00/0000", .94f, false));
            }
            language.Enabled = s.Language != "";
            var widths = new[]
            {
                2.6f * e,
                language.Enabled ? word + 1.4f * e : 0,
                1.4f * e * 3 + .85f * e + (percent > 0 ? .85f * e + 1.75f * e + .4f * e + percent : 0),
                date + 1.5f * e,
            };
            string now = place + "|" + screen + "|" + string.Join(";", widths);
            if (now == laid)
                return;
            laid = now;
            float inner = Kit.Look.Drops ? .2f * e : .35f * e,
                gap = Kit.Look.Drops ? .5f * e + 2 * inner : .1f * e,
                total = widths.Where(w => w > 0).Sum() + gap * (widths.Count(w => w > 0) - 1) + 2 * inner;
            int width = (int)Math.Ceiling(total);
            var bounds = new Rectangle(place.Right - width - Edge, place.Top - Edge, width + 2 * Edge, place.Height + 2 * Edge);
            float x = Edge + inner;
            var panes = new List<Rectangle>();
            for (int i = 0; i < Items.Count; i++)
            {
                Items[i].Radius = place.Height / 2f - .25f * e;
                if (widths[i] <= 0)
                {
                    Items[i].Box = RectangleF.Empty;
                    continue;
                }
                Items[i].Box = new RectangleF(x, Edge, widths[i], place.Height);
                if (Kit.Look.Drops)
                    panes.Add(Rectangle.Round(new RectangleF(x - inner, Edge, widths[i] + 2 * inner, place.Height)));
                x += widths[i] + gap;
            }
            if (!Kit.Look.Drops)
                panes.Add(new Rectangle(Edge, Edge, width, place.Height));
            this.panes = panes.ToArray();
            behind = null;
            SetBounds(bounds);
            Sample();
        }

        Rectangle[] panes = new Rectangle[0];

        /// <summary>Como Sample, mas a leitura e o vidro são feitos fora da tela; só a troca passa por "screen".</summary>
        public void SampleAside(Action<Action> toScreen, Action<Exception> failed)
        {
            if (Bounds.IsEmpty || !Visible || aside)
                return;
            aside = true;
            Rectangle bounds = Bounds;
            Rectangle[] shape = panes;
            int[] old = behind;
            IntPtr own = Handle;
            double radius = place.Height / 2.0;
            float k = K;
            var valid = Rectangle.Intersect(bounds, screen);
            valid.Offset(-bounds.X, -bounds.Y);
            System.Threading.ThreadPool.QueueUserWorkItem(
                delegate
                {
                    int[] fresh = null;
                    GlassSheet sheet = null;
                    Exception error = null;
                    try
                    {
                        fresh = ScreenSampler.Read(bounds, own);
                        if (fresh != null && (old == null || !fresh.SequenceEqual(old)))
                            sheet = new GlassSheet(fresh, bounds.Size, valid, shape, radius, Kit.Look, k, 0);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                    toScreen(() =>
                    {
                        aside = false;
                        if (error != null)
                        {
                            failed(error);
                            return;
                        }
                        if (sheet == null || bounds != Bounds || shape != panes)
                            return; // a ilha mudou no meio: o vidro novo já veio com ela
                        behind = fresh;
                        Sheet = sheet;
                        Wake();
                    });
                }
            );
        }

        bool aside;

        /// <summary>Relê o fundo. Só refaz o vidro se ele mudou.</summary>
        public void Sample()
        {
            if (Bounds.IsEmpty)
                return;
            var fresh = ScreenSampler.Read(Bounds, Visible ? Handle : IntPtr.Zero);
            if (fresh == null || behind != null && fresh.SequenceEqual(behind))
            {
                if (Sheet != null || fresh == null)
                    return;
            }
            behind = fresh;
            var valid = Rectangle.Intersect(Bounds, screen);
            valid.Offset(-Bounds.X, -Bounds.Y);
            Sheet = new GlassSheet(behind, Bounds.Size, valid, panes, place.Height / 2.0, Kit.Look, K, 0);
            Wake();
        }

        protected override void Render(int now)
        {
            if (Sheet == null)
                return;
            DrawAll(Bits, Surface, now);
            Push(255);
        }

        /// <summary>Onde o painel deve nascer: em cima do item clicado.</summary>
        public Point Origin(Segment from)
        {
            return new Point(Bounds.X + (int)(from.Box.Left + from.Box.Width / 2), Bounds.Y + Edge);
        }

        public Rectangle Glass
        {
            get { return Rectangle.Inflate(Bounds, -Edge, -Edge); }
        }
    }
}
