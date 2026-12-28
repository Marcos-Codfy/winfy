using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Ilha de vidro no lugar de uma parte da barra de tarefas. Cuida do tamanho, do vidro e do lugar na tela;
    /// as filhas dizem quais itens ela tem e a largura de cada um.
    /// </summary>
    abstract class IslandWindow : GlassWindow
    {
        protected readonly Func<TrayState> State;
        readonly GlassMaker glass;
        Rectangle place;
        Rectangle[] panes = new Rectangle[0];
        int[] behind;
        string laid = "";
        bool aside; // há uma leitura do fundo em andamento fora da tela

        /// <summary>Relógio da pessoa; trocável nos testes.</summary>
        public Func<DateTime> Today = () => DateTime.Now;

        /// <summary>Monitor onde a ilha está.</summary>
        public Rectangle Monitor { get; private set; }

        protected IslandWindow(string title, PaintKit kit, GlassMaker glass, Func<int> now, Action wake, Func<TrayState> state)
            : base(title, false, kit, now, wake)
        {
            this.glass = glass;
            State = state;
        }

        /// <summary>Largura de cada item, na ordem deles. Zero esconde o item.</summary>
        protected abstract float[] Widths(Painter probe);

        protected Segment Part(string name, string[] holds, Action<Segment, Painter, int> draw)
        {
            var s = new Segment
            {
                Name = name,
                Holds = holds,
                Content = draw,
                State = State,
            };
            Items.Add(s);
            return s;
        }

        /// <summary>Hora em cima e data embaixo.</summary>
        protected Segment ClockPart(Side side)
        {
            return Part("Data e hora", new string[0], (s, p, t) =>
            {
                var l = Lines(RectangleF.Inflate(s.Box, -.6f * Em, 0));
                var d = Today();
                s.Rolling(p, d.ToString("HH:mm"), l[0], side, t);
                p.Text(d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), l[1], .94f, false, side, 1);
            });
        }

        protected static float ClockWidth(Painter probe)
        {
            return Math.Max(probe.Measure("00:00", 1, true), probe.Measure("00/00/0000", .94f, false)) + 1.5f * probe.Em;
        }

        protected RectangleF[] Lines(RectangleF b)
        {
            float h = 1.28f * Em,
                y = b.Top + b.Height / 2 - h;
            return new[] { new RectangleF(b.Left, y, b.Width, h), new RectangleF(b.Left, y + h, b.Width, h) };
        }

        /// <summary>Lugar que a parte original ocupa na tela. A ilha encosta no mesmo lado direito.</summary>
        public void Place(Rectangle original, Rectangle monitor)
        {
            if (original == place && monitor == Monitor)
                return;
            place = original;
            Monitor = monitor;
            K = (original.Height + 4) / 48f;
            Em = 12 * K;
            laid = "";
            Arrange();
        }

        /// <summary>Recalcula larguras. Só mexe na janela se algo mudou de tamanho.</summary>
        public void Arrange()
        {
            if (place.IsEmpty)
                return;
            float e = Em;
            float[] widths;
            using (var one = new Bitmap(1, 1))
            using (var probe = new Painter(Graphics.FromImage(one), Kit, e))
                widths = Widths(probe);
            string now = place + "|" + Monitor + "|" + string.Join(";", widths);
            if (now == laid)
                return;
            laid = now;
            bool drops = Kit.Look.Drops;
            float inner = drops ? .2f * e : .35f * e,
                gap = drops ? .5f * e + 2 * inner : .1f * e,
                total = widths.Where(w => w > 0).Sum() + gap * (widths.Count(w => w > 0) - 1) + 2 * inner;
            int width = (int)Math.Ceiling(total);
            var bounds = new Rectangle(place.Right - width - Edge, place.Top - Edge, width + 2 * Edge, place.Height + 2 * Edge);
            float x = Edge + inner;
            var shapes = new List<Rectangle>();
            for (int i = 0; i < Items.Count; i++)
            {
                Items[i].Radius = place.Height / 2f - .25f * e;
                if (widths[i] <= 0)
                {
                    Items[i].Box = RectangleF.Empty;
                    continue;
                }
                Items[i].Box = new RectangleF(x, Edge, widths[i], place.Height);
                if (drops)
                    shapes.Add(Rectangle.Round(new RectangleF(x - inner, Edge, widths[i] + 2 * inner, place.Height)));
                x += widths[i] + gap;
            }
            if (!drops)
                shapes.Add(new Rectangle(Edge, Edge, width, place.Height));
            panes = shapes.ToArray();
            behind = null;
            SetBounds(bounds);
            Sample();
        }

        /// <summary>Primeira vez na tela, já com o vidro pronto.</summary>
        public void Appear()
        {
            Sample();
            Wake();
            Show();
            Frame();
        }

        /// <summary>Relê o fundo. Só refaz o vidro se ele mudou.</summary>
        void Sample()
        {
            if (Bounds.IsEmpty)
                return;
            var fresh = glass.Read(Bounds, Visible ? Handle : IntPtr.Zero);
            bool same = fresh == null || behind != null && fresh.SequenceEqual(behind);
            if (same && (Sheet != null || fresh == null))
                return;
            behind = fresh;
            Sheet = Glaze(fresh, Bounds, panes);
            Wake();
        }

        /// <summary>Como Sample, mas a leitura e o vidro são feitos fora da tela; só a troca passa por "toScreen".</summary>
        public void SampleAside(Action<Action> toScreen, Action<Exception> failed)
        {
            if (Bounds.IsEmpty || !Visible || aside)
                return;
            aside = true;
            Rectangle bounds = Bounds;
            Rectangle[] shape = panes;
            int[] old = behind;
            IntPtr own = Handle;
            ThreadPool.QueueUserWorkItem(
                delegate
                {
                    int[] fresh = null;
                    GlassSheet sheet = null;
                    Exception error = null;
                    try
                    {
                        fresh = glass.Read(bounds, own);
                        if (fresh != null && (old == null || !fresh.SequenceEqual(old)))
                            sheet = Glaze(fresh, bounds, shape);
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

        GlassSheet Glaze(int[] pixels, Rectangle bounds, Rectangle[] shape)
        {
            return glass.Make(pixels, bounds, Monitor, shape, place.Height / 2.0, K);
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

        /// <summary>Lugar do vidro na tela, sem a margem da sombra.</summary>
        public Rectangle Pane
        {
            get { return Rectangle.Inflate(Bounds, -Edge, -Edge); }
        }
    }
}
