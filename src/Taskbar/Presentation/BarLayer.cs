using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Bar.Presentation;
using Winfy.Taskbar.Domain;
using Winfy.Taskbar.Infrastructure;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>
    /// Acabamento de uma barra de tarefas. Uma janela presa à barra desenha o que fica dentro dela;
    /// outra, solta logo atrás, desenha a borda suave e a sombra em volta das ilhas.
    /// </summary>
    sealed class BarLayer : IDisposable
    {
        const int Through = 0x20 | 0x80000 | 0x8000000; // cliques passam, com transparência, sem foco
        const int Child = 0x40000000,
            Shown = 0x10000000,
            Popup = unchecked((int)0x80000000),
            ToolWindow = 0x80,
            TopMost = 0x8;
        const uint KeepSize = 0x0001,
            KeepPlace = 0x0002,
            NoActivate = 0x0010,
            ShowIt = 0x0040;

        readonly IntPtr bar;
        readonly NativeWindow inner = new NativeWindow(),
            outer = new NativeWindow();
        readonly LayerCanvas canvas = new LayerCanvas();
        readonly IslandTrack track = new IslandTrack();
        readonly BarCut cut;
        Rectangle[] islands = new Rectangle[0];
        Color[] tones = new Color[0]; // cor da barra na ponta esquerda e na direita de cada ilha
        IslandShape shape;
        string shown = "",
            places = "";
        Point origin;
        Size full;
        bool rimmed,
            covered;
        int movedAt,
            sampleAt;
        IntPtr start,
            tray,
            tasks;
        Slide startLeft;
        Rectangle button;

        public bool Moving { get; private set; }

        /// <summary>A barra do monitor principal, a única que recebe a bandeja de vidro.</summary>
        public readonly bool Main;
        public bool Visible { get; private set; }

        /// <summary>As ilhas já foram recortadas na barra.</summary>
        public bool Divided
        {
            get { return cut.Done && islands.Length > 0; }
        }

        /// <summary>Deixa a ilha da bandeja fora do recorte, para a de vidro ocupar o lugar.</summary>
        public bool WithoutTray;

        /// <summary>Camada viva por cima dos aplicativos; nulo quando não é usada.</summary>
        public AppsWindow Apps;

        /// <summary>Onde a bandeja original fica na tela, ou vazio se ela não está recortada.</summary>
        public Rectangle TrayArea { get; private set; }

        public bool Owns(IntPtr window)
        {
            return window == start || window == tray || window == tasks;
        }

        public BarLayer(IntPtr bar)
        {
            this.bar = bar;
            cut = new BarCut(bar);
            Main = bar == FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            outer.CreateHandle(
                new CreateParams
                {
                    Style = Popup,
                    ExStyle = Through | ToolWindow | TopMost,
                    Caption = "Winfy Borda",
                }
            );
        }

        /// <summary>Acompanha a barra. Devolve verdadeiro quando os botões saíram do lugar e vale medir de novo.</summary>
        /// <param name="parts">Blocos medidos na tela; nulo sem ilhas.</param>
        /// <param name="time">Quando os blocos foram medidos.</param>
        public bool Follow(Bitmap art, Rectangle[] parts, int time, bool light, bool centered, int now)
        {
            Rect b;
            if (!GetWindowRect(bar, out b) || b.Right <= b.Left || b.Bottom <= b.Top)
                return false;
            origin = new Point(b.Left, b.Top);
            full = new Size(b.Right - b.Left, b.Bottom - b.Top);
            var area = new Rectangle(Point.Empty, full);
            if (shape == null || shape.Scale != area.Height / 48f)
                shape = new IslandShape(area.Height / 48f);

            int delay;
            bool moved = FollowButtons(area, now, out delay);
            FollowIslands(parts, time, area, centered, moved ? delay : (int?)null, now);
            Moving = startLeft.Moving(now) || track.Moving(now);
            if (!covered && !Moving && sampleAt != 0 && now - sampleAt >= 0)
            {
                sampleAt = 0;
                Sample();
            }

            Draw(art, area, light, now);
            ShowRim();
            return moved;
        }

        bool FollowButtons(Rectangle area, int now, out int delay)
        {
            start = FindWindowEx(bar, IntPtr.Zero, "Start", null);
            tray = FindWindowEx(bar, IntPtr.Zero, "TrayNotifyWnd", null);
            IntPtr rebar = FindWindowEx(bar, IntPtr.Zero, "ReBarWindow32", null);
            tasks = rebar == IntPtr.Zero ? rebar : FindWindowEx(rebar, IntPtr.Zero, "MSTaskSwWClass", null);

            var old = button;
            button = Place(start);
            string spots = button + ";" + Place(tray) + ";" + Place(tasks);
            bool moved = spots != places;
            places = spots;
            if (moved)
                movedAt = now;
            // Ao fechar um aplicativo, o Windows primeiro some com o ícone e só depois junta os outros.
            bool shrink = button.Left > old.Left;
            delay = shrink ? (covered ? 285 : 185) : 25; // a camada viva mostra os ícones um pouco depois da barra
            if (old.IsEmpty || Math.Abs(button.Left - old.Left) > area.Height * 6)
                startLeft = new Slide(button.Left);
            else
                startLeft.Go(button.Left, now, delay);
            return moved;
        }

        void FollowIslands(Rectangle[] parts, int time, Rectangle area, bool centered, int? delay, int now)
        {
            var goal = IslandPlan.Goal(parts, origin, area, button, centered, time - movedAt, now - movedAt);
            var trayIsland = Rectangle.Empty;
            if (WithoutTray)
                goal = IslandPlan.TakeTray(goal, area, out trayIsland);
            if (!trayIsland.IsEmpty)
                trayIsland.Offset(origin);
            TrayArea = trayIsland;
            track.Aim(goal, now, delay);

            var next = track.At(now, area.Height);
            if (next.Length != islands.Length)
                tones = new Color[0];
            if (!next.SequenceEqual(islands))
            {
                islands = next;
                sampleAt = now + 250;
            } // relê a cor quando a barra terminar de se redesenhar
            bool cover = Apps != null && Apps.Covers && islands.Length > 0;
            if (cover != covered)
            {
                covered = cover;
                shown = "";
                if (covered)
                    Apps.BackgroundChanged();
            } // sem a borda antiga atrás, o fundo é lido de novo
            cut.Apply(islands, covered, shape);
        }

        void Draw(Bitmap art, Rectangle area, bool light, int now)
        {
            int alpha = Opacity(bar);
            bool dressed = Apps != null && Apps.Visible; // a camada viva já desenha o ícone do Iniciar
            var icon = new Rectangle((int)Math.Round(startLeft.At(now)), button.Top, button.Width, button.Height);
            string look = string.Join(
                "|",
                origin,
                area.Size,
                icon,
                light,
                alpha,
                inner.Handle,
                art == null ? 0 : art.GetHashCode(),
                covered ? "" : string.Join(";", islands) + "|" + string.Join(";", tones),
                dressed
            );
            if (Apps != null)
                Apps.SetStart(art, icon);
            if (look != shown)
            {
                Paint(area.Size, dressed ? null : art, icon, alpha / 255.0, light);
                shown = look;
                if (!Moving)
                    Behind();
            }
            if (inner.Handle != IntPtr.Zero && GetWindow(bar, 5) != inner.Handle)
                SetWindowPos(inner.Handle, IntPtr.Zero, 0, 0, 0, 0, KeepSize | KeepPlace | NoActivate | ShowIt); // na frente do desenho da barra
        }

        void Paint(Size size, Bitmap art, Rectangle icon, double opacity, bool light)
        {
            canvas.Clear(size, shape.Spread);
            bool ready = tones.Length == islands.Length * 2;
            for (int i = 0; i < islands.Length && !covered; i++) // com o vidro por cima, só falta o ícone do Iniciar
                canvas.Island(shape, islands[i], ready ? tones[2 * i] : Color.Black, ready ? tones[2 * i + 1] : Color.Black, opacity, light);
            if (!covered)
                canvas.SendAround(outer.Handle, origin);
            if (inner.Handle != IntPtr.Zero)
                canvas.SendInside(inner.Handle, art, icon);
        }

        // Em tela cheia a barra some, e a borda some junto.
        void ShowRim()
        {
            bool colored = covered || tones.Length > 0 && tones.Length == islands.Length * 2;
            Visible = colored && IsWindowVisible(bar) && (Moving && Visible || islands.Any(OnTop));
            bool rim = Visible && !covered;
            if (rim == rimmed)
                return;
            rimmed = rim;
            ShowWindow(outer.Handle, rim ? 8 : 0);
            if (rim)
                Behind();
        }

        /// <summary>Passa à camada viva onde estão as ilhas, ou a barra toda quando ela é inteira.</summary>
        public void Dress()
        {
            var whole = new Rectangle(Point.Empty, full);
            bool show =
                islands.Length > 0
                    ? Visible || !covered && IsWindowVisible(bar) && islands.Any(OnTop)
                    : IsWindowVisible(bar) && OnTop(whole);
            Apps.Place(new Rectangle(origin, full), islands.Length > 0 ? islands : new[] { whole }, show, Moving);
        }

        /// <summary>Uma vez por segundo: repõe o que o Windows tiver desfeito e atualiza a cor da borda.</summary>
        public void Check()
        {
            if (inner.Handle != IntPtr.Zero && !IsWindow(inner.Handle))
                inner.ReleaseHandle();
            if (inner.Handle == IntPtr.Zero)
                try
                {
                    inner.CreateHandle(
                        new CreateParams
                        {
                            Style = Child | Shown,
                            ExStyle = Through,
                            Parent = bar,
                            Caption = "Winfy Iniciar",
                        }
                    );
                }
                catch (System.ComponentModel.Win32Exception) { } // com o menu Iniciar aberto o Windows recusa: tenta na próxima vez. As ilhas não dependem disto.
            cut.Check();
            if (sampleAt == 0 && !covered)
                Sample();
            if (rimmed)
                Behind();
        }

        void Sample()
        {
            tones = BarTones.Read(islands, tones, origin, shape == null ? 1 : shape.Scale, OnTop);
        }

        void Behind()
        {
            SetWindowPos(outer.Handle, bar, 0, 0, 0, 0, KeepSize | KeepPlace | NoActivate);
        }

        bool OnTop(Rectangle r)
        {
            return GetAncestor(WindowFromPoint(new Point(origin.X + r.Left + 4, origin.Y + r.Top + r.Height / 2)), 2) == bar;
        }

        // Lugar de uma janela em relação à barra.
        Rectangle Place(IntPtr window)
        {
            Rect r;
            if (window == IntPtr.Zero || !GetWindowRect(window, out r) || r.Right <= r.Left)
                return Rectangle.Empty;
            return Rectangle.FromLTRB(r.Left - origin.X, r.Top - origin.Y, r.Right - origin.X, r.Bottom - origin.Y);
        }

        static int Opacity(IntPtr window)
        {
            return Math.Max((byte)1, TaskbarGlass.AlphaOf(window));
        }

        public void Dispose()
        {
            cut.Dispose();
            inner.DestroyHandle();
            outer.DestroyHandle();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int Left,
                Top,
                Right,
                Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);

        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr window, uint kind);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    }
}
