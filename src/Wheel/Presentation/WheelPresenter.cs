using System;
using System.Windows.Forms;
using Winfy.Desktop.Application;
using Winfy.Tray.Application;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Presentation
{
    /// <summary>O que as roletas usam da área de trabalho.</summary>
    sealed class WheelDesk
    {
        public IScreenReader Reader;
        public IMotion Motion;
        public IPlaces Places;
        public IPointer Pointer;
        public IFocus Focus;
        public IShortcuts Shortcuts;

        /// <summary>Faz uma janela aceitar arquivos arrastados.</summary>
        public Func<IntPtr, IFileDrop> Accept;
    }

    /// <summary>Junta atalhos, roletas e avisos. O relógio de quadros só anda com algo na tela.</summary>
    sealed class WheelPresenter : ISay, IDisposable
    {
        readonly PaintKit kit;
        readonly WheelDesk desk;
        readonly ConvertService converts;
        readonly Action<Exception> broken;
        readonly IDisposable[] owned;
        readonly ConvertWheel files;
        readonly ToolWheel deck;
        readonly StatusWindow status;
        readonly Timer pulse = new Timer { Interval = 40 };
        readonly FramePacer pacer;
        bool closed,
            drawing;

        public WheelPresenter(
            WheelOptions options,
            PaintKit kit,
            IRunner run,
            ConvertService converts,
            Tool[] tools,
            WheelDesk desk,
            Action<Exception> onBroken,
            params IDisposable[] owned
        )
        {
            this.kit = kit;
            this.converts = converts;
            this.desk = desk;
            this.owned = owned;
            broken = onBroken;
            pacer = new FramePacer(() => Guarded(Draw));
            pulse.Tick += delegate
            {
                Guarded(Draw);
            };
            Func<int> clock = () => run.Now;
            var glass = new GlassMaker(desk.Reader, kit.Look);
            status = new StatusWindow(kit, glass, clock, Wake);
            converts.Changed += s => Guarded(() => Tell(s));
            if (options.Convert)
            {
                var window = new WheelWindow("Winfy Converter", false, kit, glass, clock, Wake);
                files = new ConvertWheel(window, converts, desk.Pointer, desk.Places, desk.Accept(window.Handle), clock, this, Guarded);
                desk.Shortcuts.Convert += () => Guarded(OpenFiles);
                desk.Shortcuts.Escape += () => Guarded(files.Cancel);
            }
            deck = new ToolWheel(
                new WheelWindow("Winfy Ferramentas", true, kit, glass, clock, Wake),
                tools,
                desk.Focus,
                desk.Places,
                clock,
                this,
                Guarded
            );
            if (options.Tools)
                desk.Shortcuts.Tools += () => Guarded(deck.Toggle);
        }

        void OpenFiles()
        {
            files.Probe();
            Wake();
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

        public void Say(string title, string detail)
        {
            Show(title, detail, -1, null, null, 3200);
        }

        void Show(string title, string detail, double ratio, string action, Action act, int stay)
        {
            status.Tell(title, detail, ratio, action, act, stay, desk.Places.Bar);
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            Widget.Still = !desk.Motion.On;
            desk.Shortcuts.Check();
            deck.Second();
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
                status.Tick();
                bool moving = deck.Frame() | status.Frame() | (files != null && files.Frame());
                if (closed)
                    return;
                if (moving)
                    pacer.Ask();
                else if (!status.Visible && !deck.Busy && (files == null || !files.Visible))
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

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            pulse.Dispose();
            pacer.Dispose();
            desk.Shortcuts.Dispose();
            converts.Dispose();
            if (files != null)
                files.Dispose();
            deck.Dispose();
            status.Dispose();
            kit.Dispose();
            foreach (var o in owned)
                o.Dispose();
        }
    }
}
