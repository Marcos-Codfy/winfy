using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Tray.Presentation
{
    /// <summary>Conteúdo de um painel. Para um painel novo, basta criar outra implementação.</summary>
    interface IPopupView
    {
        string Name { get; }
        SizeF Size { get; } // em "em"
        Widget[] Build(float em, PointF corner);
    }

    /// <summary>Painel com mais de uma página: Esc volta uma antes de fechar.</summary>
    interface IStepBack
    {
        bool StepBack();
    }

    /// <summary>Painel com dados que mudam enquanto ele está aberto, como a lista de redes.</summary>
    interface ILiveView : IPopupView
    {
        void Start();
        void Tick();
        void Stop();
    }

    /// <summary>Painel que nasce da ilha e volta para dentro dela. Fecha ao clicar fora. Esc volta uma tela ou, na primeira, fecha.</summary>
    sealed class PopupWindow : GlassWindow
    {
        const int GrowTime = 430,
            SinkTime = 210,
            EnterTime = 380;
        readonly Action closed;
        Rectangle box;
        PointF origin;
        int opened,
            closing = -1;
        bool ended,
            lent;
        Point source;
        Rectangle above,
            screen;
        public IPopupView View { get; private set; }
        public Segment Source { get; private set; }

        public PopupWindow(PaintKit kit, Func<int> now, Action wake, Action closed)
            : base("Winfy Painel", true, kit, now, wake)
        {
            this.closed = closed;
        }

        // Entram em sequência; com muitos itens, o intervalo diminui para o painel não demorar a ficar pronto.
        double Step
        {
            get { return Math.Min(32, 420.0 / Math.Max(1, Items.Count)); }
        }
        public bool Closing
        {
            get { return closing != -1; }
        }

        public void Open(IPopupView view, Segment source, Point origin, Rectangle above, Rectangle screen, float k)
        {
            View = view;
            Source = source;
            K = k;
            Em = 15 * k;
            this.source = origin;
            this.above = above;
            this.screen = screen;
            Lay(IntPtr.Zero); // ainda fora da tela: a leitura do fundo sai limpa
            Items.AddRange(view.Build(Em, new PointF(box.Left, box.Top)));
            opened = Clock();
            Render(opened);
            Show();
            Wake();
        }

        void Lay(IntPtr own)
        {
            float k = K;
            int m = (int)(24 * k); // espaço para a sombra e para o pulo da abertura
            var size = new Size((int)Math.Ceiling(View.Size.Width * Em), (int)Math.Ceiling(View.Size.Height * Em));
            int left = Math.Max(screen.Left + (int)(8 * k), Math.Min(above.Right, screen.Right - (int)(8 * k)) - size.Width),
                top = above.Top - (int)(9 * k) - size.Height;
            var bounds = new Rectangle(left - m, top - m, size.Width + 2 * m, size.Height + 2 * m);
            box = new Rectangle(m, m, size.Width, size.Height);
            origin = new PointF(source.X - bounds.X, source.Y - bounds.Y);
            var behind = ScreenSampler.Read(bounds, own);
            SetBounds(bounds);
            var valid = Rectangle.Intersect(bounds, screen);
            valid.Offset(-bounds.X, -bounds.Y);
            Sheet = new GlassSheet(
                behind ?? new int[bounds.Width * bounds.Height],
                bounds.Size,
                valid,
                new[] { box },
                2 * Em,
                Kit.Look,
                k,
                Kit.Look.Lift
            );
        }

        /// <summary>Troca o conteúdo sem fechar, como ao mudar o mês.</summary>
        public void Refill()
        {
            if (Closing)
                return;
            var old = Items.OfType<IDisposable>().ToList();
            if (new Size((int)Math.Ceiling(View.Size.Width * Em), (int)Math.Ceiling(View.Size.Height * Em)) != box.Size)
                Lay(Handle); // cresceu ou encolheu
            var focus = Items.FirstOrDefault(w => w.Focused);
            Replace(View.Build(Em, new PointF(box.Left, box.Top)));
            foreach (var d in old)
                if (!Items.Contains((Widget)d))
                    d.Dispose();
            if (focus == null || Items.Any(w => w.Focused))
                return; // quem usa o teclado continua no mesmo ponto da tela
            var middle = new PointF(focus.Box.Left + focus.Box.Width / 2, focus.Box.Top + focus.Box.Height / 2);
            var same = Items.LastOrDefault(w => w.Contains(middle));
            if (same != null)
                same.Focused = true;
        }

        public void Close()
        {
            if (closing != -1 || ended)
                return;
            closing = Clock();
            Wake();
        }

        protected override bool Entering(int now)
        {
            return closing != -1 || now - opened < Math.Max(GrowTime, 60 + Items.Count * Step + EnterTime) && !Widget.Still;
        }

        protected override double EnterOf(int index, int now)
        {
            int born = Items[index].Born;
            return Widget.Still ? 1
                : born != 0 ? Math.Min(1, (now - born) / (double)EnterTime)
                : Math.Max(0, (now - opened - 60 - index * Step) / (double)EnterTime);
        }

        public override bool Frame()
        {
            if (closing != -1 && (Widget.Still || Clock() - closing >= SinkTime))
            {
                if (!ended)
                {
                    ended = true;
                    Hide();
                    closed();
                }
                return false;
            }
            return base.Frame();
        }

        protected override void Render(int now)
        {
            double sx = 1,
                sy = 1,
                fade = 1;
            if (closing != -1)
            {
                double t = Ease.In.At((now - closing) / (double)SinkTime);
                sx = 1 - .84 * t;
                sy = 1 - .96 * t;
                fade = 1 - t * t;
            }
            else if (!Widget.Still)
            {
                double t = Ease.Grow.At((now - opened) / (double)GrowTime);
                sx = .16 + .84 * t;
                sy = .05 + .95 * t;
            }
            DrawStretched(now, origin, sx, sy, fade);
        }

        protected override void OnDeactivate()
        {
            if (!lent)
                Close();
        }

        /// <summary>O Windows vai pegar o foco por um instante: isso não fecha o painel.</summary>
        public void Lend()
        {
            lent = true;
        }

        /// <param name="windows">A janela da frente é a que pegou o foco emprestado?</param>
        public void Retake(Func<bool> windows)
        {
            if (!lent)
                return;
            lent = false;
            if (Closing || InFront)
                return;
            if (windows())
                Focus();
            else
                Close(); // a pessoa já foi para outro programa
        }

        protected override bool OnKey(Keys key, bool shift)
        {
            if (key == Keys.Escape)
            {
                var back = Items.OfType<BackButton>().FirstOrDefault();
                var pages = View as IStepBack;
                if (back != null && !Closing)
                    back.Run();
                else if (pages == null || Closing || !pages.StepBack())
                    Close();
                return true;
            }
            var field = Items.OfType<TextField>().FirstOrDefault(f => f.Focused);
            if (field != null && key == Keys.Enter)
            {
                field.Submit();
                Wake();
                return true;
            }
            if (field != null && key != Keys.Tab && key != Keys.Up && key != Keys.Down)
                return false; // o texto chega por OnChar
            var able = Items
                .Where(w =>
                    w.Enabled
                    && (
                        w.Area != null
                            ? w.Run != null || w is SliderTile
                            : w.Contains(new PointF(w.Box.Left + w.Box.Width / 2, w.Box.Top + w.Box.Height / 2))
                    )
                )
                .ToList();
            if (able.Count == 0)
                return false;
            int at = able.FindIndex(w => w.Focused);
            if (key == Keys.Enter || key == Keys.Space)
            {
                if (at >= 0)
                    Activate(able[at]);
                return true;
            }
            if (key == Keys.Apps || key == Keys.F10 && shift)
            {
                if (at >= 0)
                    OpenMenu(able[at], new PointF(able[at].Box.Left + able[at].Box.Width / 2, able[at].Box.Top + able[at].Box.Height / 2));
                return true;
            }
            var slider = at >= 0 ? able[at] as SliderTile : null;
            if (slider != null && (key == Keys.Left || key == Keys.Right))
            {
                slider.Nudge(key == Keys.Right ? 1 : -1, Clock());
                Wake();
                return true;
            }
            int to =
                key == Keys.Tab ? (at + (shift ? -1 : 1) + able.Count + (at < 0 && shift ? 1 : 0)) % able.Count
                : key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ? Toward(able, at, key)
                : -1;
            if (to < 0)
                return false;
            foreach (var w in able)
                w.Focused = false;
            able[to].Focused = true;
            if (able[to].Area != null)
                able[to].Area.Reveal(able[to], Clock());
            Wake();
            return true;
        }

        protected override void OnChar(char c)
        {
            var f = Items.OfType<TextField>().FirstOrDefault(x => x.Focused);
            if (f != null)
            {
                f.Type(c);
                Wake();
            }
        }

        // Setas: o item mais próximo naquela direção.
        static int Toward(System.Collections.Generic.List<Widget> list, int at, Keys key)
        {
            if (at < 0)
                return 0;
            var a = list[at].Box;
            double best = double.MaxValue;
            int found = at;
            for (int i = 0; i < list.Count; i++)
            {
                if (i == at)
                    continue;
                double dx = list[i].Box.Left + list[i].Box.Width / 2 - a.Left - a.Width / 2,
                    dy = list[i].Box.Top + list[i].Box.Height / 2 - a.Top - a.Height / 2;
                double ahead = key == Keys.Left ? -dx
                    : key == Keys.Right ? dx
                    : key == Keys.Up ? -dy
                    : dy,
                    side = Math.Abs(key == Keys.Left || key == Keys.Right ? dy : dx);
                if (ahead > 4 && ahead + side * 2.5 < best)
                {
                    best = ahead + side * 2.5;
                    found = i;
                }
            }
            return found;
        }

        public override void Dispose()
        {
            foreach (var d in Items.OfType<IDisposable>())
                d.Dispose();
            base.Dispose();
        }
    }
}
