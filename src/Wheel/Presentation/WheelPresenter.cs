using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Tray.Application;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;
using Winfy.Wheel.Infrastructure;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Junta atalhos, roletas, conversão e ferramentas. O relógio de quadros só anda com algo na tela.</summary>
    sealed class WheelPresenter : ISay, IDisposable
    {
        const int ProbeTime = 700,
            LetGo = 260;
        readonly PaintKit kit;
        readonly IRunner run;
        readonly ConvertService converts;
        readonly Tool[] tools;
        readonly Shortcuts shortcuts;
        readonly Action<Exception> broken;
        readonly IDisposable[] owned;
        readonly WheelWindow files,
            deck;
        readonly StatusWindow status;
        readonly FileDrop drop;
        readonly Timer pulse = new Timer { Interval = 40 };
        readonly FramePacer pacer;
        string[] dragged = new string[0];
        Format[] formats = new Format[0];
        IntPtr front;
        int probed,
            released;
        Action later;
        int laterAt;
        bool closed,
            drawing;

        public WheelPresenter(
            WheelOptions options,
            PaintKit kit,
            IRunner run,
            ConvertService converts,
            Tool[] tools,
            Shortcuts shortcuts,
            Action<Exception> onBroken,
            params IDisposable[] owned
        )
        {
            this.kit = kit;
            this.run = run;
            this.converts = converts;
            this.tools = tools;
            this.shortcuts = shortcuts;
            this.owned = owned;
            broken = onBroken;
            pacer = new FramePacer(() => Guarded(Draw));
            pulse.Tick += delegate
            {
                Guarded(Draw);
            };
            status = new StatusWindow(kit, () => run.Now, Wake);
            if (options.Convert)
            {
                files = new WheelWindow("Winfy Converter", false, kit, () => run.Now, Wake);
                drop = new FileDrop(files.Handle)
                {
                    Entered = f => Guarded(() => Entered(f)),
                    Left = () => Guarded(() => files.Aim(new Point(-99999, 0))),
                    Dropped = p => Guarded(() => Dropped(p)),
                };
                drop.Over = p =>
                {
                    bool on = false;
                    Guarded(() => on = files.Aim(p));
                    return on;
                };
                files.Picked += i =>
                    Guarded(() =>
                    {
                        if (i < 0)
                            files.Close(false);
                    });
                converts.Changed += s => Guarded(() => Tell(s));
                shortcuts.Convert += () => Guarded(Probe);
                shortcuts.Escape += () =>
                {
                    if (files.Visible)
                        Guarded(() => files.Close(false));
                };
            }
            if (options.Tools)
            {
                deck = new WheelWindow("Winfy Ferramentas", true, kit, () => run.Now, Wake);
                deck.Picked += i => Guarded(() => Picked(i));
                shortcuts.Tools += () => Guarded(Toggle);
            }
        }

        // ---- conversão ----
        void Probe()
        {
            if (files.Visible || !Shortcuts.Holding)
                return;
            Point at;
            float k;
            Rectangle screen;
            Where(out at, out screen, out k);
            dragged = new string[0];
            released = 0;
            probed = run.Now;
            files.Probe(at, k);
            mouse_event(1, 1, 0, 0, UIntPtr.Zero);
            mouse_event(1, -1, 0, 0, UIntPtr.Zero); // o Windows só olha a janela nova quando o ponteiro se mexe
            Wake();
        }

        void Entered(string[] list)
        {
            if (!files.Probing)
                return;
            dragged = Formats.Together(list);
            Point at;
            float k;
            Rectangle screen;
            Where(out at, out screen, out k);
            if (dragged.Length == 0)
            {
                files.Close(false);
                if (list.Length > 0)
                    Say("Sem conversão para este arquivo", System.IO.Path.GetFileName(list[0]));
                return;
            }
            formats = Formats.For(dragged[0]);
            files.Open_(
                formats
                    .Select(f => new WheelItem
                    {
                        Name = f.Name,
                        Tag = f.Quality,
                        Note = () => f.Note,
                    })
                    .ToArray(),
                dragged.Length == 1 ? System.IO.Path.GetFileName(dragged[0]) : dragged.Length + " arquivos",
                "Arraste até o formato",
                "Solte aqui: cancela",
                at,
                screen,
                k
            );
        }

        void Dropped(Point at)
        {
            bool open = files.Open;
            int i = open && files.Aim(at) ? files.Index : -1;
            files.Close(i >= 0);
            if (i >= 0)
                converts.Add(dragged, formats[i]);
        }

        // Botão solto fora da roleta, ou nada sendo arrastado: fecha.
        void Watch(int now)
        {
            if (files == null || !files.Visible)
                return;
            if (files.Probing && now - probed > ProbeTime)
            {
                files.Close(false);
                return;
            }
            if (Shortcuts.Holding)
                released = 0;
            else if (released == 0)
                released = now == 0 ? 1 : now;
            else if (now - released > LetGo)
                files.Close(false);
        }

        void Tell(ConvertStatus s)
        {
            bool work = s.Stage == ConvertStage.Working,
                done = s.Stage == ConvertStage.Done;
            Show(
                s.Title,
                s.Detail,
                work ? s.Ratio : -1,
                work ? "Cancelar"
                    : done ? "Desfazer"
                    : null,
                work ? (Action)converts.Cancel : () => converts.Undo(),
                work ? 0
                    : done ? 7000
                    : s.Stage == ConvertStage.Failed ? 6000
                    : 2600
            );
        }

        // ---- ferramentas ----
        void Toggle()
        {
            if (deck.Visible)
            {
                Picked(-1);
                return;
            }
            front = GetForegroundWindow();
            foreach (var p in tools.OfType<PinTool>())
                p.Front = front;
            Point at;
            float k;
            Rectangle screen;
            Where(out at, out screen, out k);
            deck.Open_(
                tools
                    .Select(t => new WheelItem
                    {
                        Icon = t.Icon,
                        Name = t.Name,
                        Live = t.On,
                        Note = () => t.Note,
                        Tag = t.On ? "Ligado" : "",
                    })
                    .ToArray(),
                "Ferramentas",
                "Aponte e clique",
                "Esc fecha",
                at,
                screen,
                k
            );
        }

        void Picked(int i)
        {
            if (!deck.Open)
                return;
            bool mine = GetForegroundWindow() == deck.Handle;
            deck.Close(i >= 0);
            if (mine && IsWindow(front))
                SetForegroundWindow(front); // quem estava digitando continua de onde parou
            if (i < 0)
                return;
            var tool = tools[i];
            var window = front;
            later = () => tool.Use(window, this);
            laterAt = run.Now + 300; // espera a roleta sair da tela para não aparecer na captura
        }

        // ---- avisos ----
        public void Say(string title, string detail)
        {
            Show(title, detail, -1, null, null, 3200);
        }

        void Show(string title, string detail, double ratio, string action, Action act, int stay)
        {
            var bar = FindWindow("Shell_TrayWnd", null);
            Box r;
            var screen = Screen.PrimaryScreen.Bounds;
            int bottom = screen.Bottom - 48;
            float k = 1;
            if (GetWindowRect(bar, out r) && r.Right > r.Left)
            {
                screen = Screen.FromHandle(bar).Bounds;
                k = (r.Bottom - r.Top) / 48f;
                bottom = Math.Min(r.Top, screen.Bottom);
            }
            status.Tell(title, detail, ratio, action, act, stay, screen, bottom, k);
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            bool motion = true;
            SystemParametersInfo(0x1042, 0, ref motion, 0);
            Widget.Still = !motion;
            shortcuts.Check();
            foreach (var t in tools)
                t.Second(this);
        }

        void Wake()
        {
            if (closed)
                return;
            if (!pulse.Enabled)
                pulse.Start();
            pacer.Ask();
        }

        void Draw()
        {
            if (drawing)
                return;
            drawing = true;
            try
            {
                int now = run.Now;
                Watch(now);
                status.Tick();
                if (later != null && now - laterAt >= 0)
                {
                    var act = later;
                    later = null;
                    act();
                }
                bool moving = status.Frame();
                if (files != null)
                    moving |= files.Frame();
                if (deck != null)
                    moving |= deck.Frame();
                if (closed)
                    return;
                if (moving)
                    pacer.Ask();
                else if (later == null && !status.Visible && (files == null || !files.Visible) && (deck == null || !deck.Visible))
                    pulse.Stop();
            }
            finally
            {
                drawing = false;
            }
        }

        void Guarded(Action work)
        {
            if (closed)
                return;
            try
            {
                work();
            }
            catch (Exception ex)
            {
                broken(ex);
            }
        }

        static void Where(out Point at, out Rectangle screen, out float k)
        {
            at = Cursor.Position;
            var s = Screen.FromPoint(at);
            screen = s.Bounds;
            uint x,
                y;
            k = GetDpiForMonitor(MonitorFromPoint(at, 2), 0, out x, out y) == 0 ? x / 96f : 1;
        }

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            pulse.Dispose();
            pacer.Dispose();
            shortcuts.Dispose();
            converts.Dispose();
            foreach (var t in tools)
                t.Dispose();
            if (drop != null)
                drop.Dispose();
            if (files != null)
                files.Dispose();
            if (deck != null)
                deck.Dispose();
            status.Dispose();
            kit.Dispose();
            foreach (var o in owned)
                o.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Box
        {
            public int Left,
                Top,
                Right,
                Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string type, string title);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Box rect);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern void mouse_event(int flags, int x, int y, int data, UIntPtr extra);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Point at, int flags);

        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(int action, int value, [MarshalAs(UnmanagedType.Bool)] ref bool result, int flags);
    }
}
