using System;
using System.Windows.Forms;
using Winfy.Desktop.Application;
using Winfy.Notice.Application;
using Winfy.Tray.Application;
using Winfy.Tray.Presentation;

namespace Winfy.Notice.Presentation
{
    /// <summary>Junta o serviço, a janela e o relógio de quadros, que só anda com o aviso na tela.</summary>
    sealed class NoticePresenter : IDisposable
    {
        readonly IRunner run;
        readonly PaintKit kit;
        readonly INativeNotice native;
        readonly IPlaces places;
        readonly IMotion motion;
        readonly NoticeService pc;
        readonly NoticeWindow window;
        readonly Timer pulse = new Timer { Interval = 60 };
        readonly FramePacer pacer;
        readonly Action<Exception> broken;
        readonly IDisposable[] owned;
        bool closed,
            drawing;

        public NoticePresenter(
            PaintKit kit,
            GlassMaker glass,
            NoticeService service,
            INativeNotice native,
            IPlaces places,
            IMotion motion,
            IRunner run,
            Action<Exception> onBroken,
            params IDisposable[] owned
        )
        {
            this.kit = kit;
            this.native = native;
            this.places = places;
            this.motion = motion;
            this.run = run;
            this.owned = owned;
            pc = service;
            broken = onBroken;
            window = new NoticeWindow(kit, glass, () => run.Now, Wake, pc);
            pc.Changed += window.Wake;
            pc.Show += (kind, limit) => Guarded(() => Tell(kind, limit));
            native.Shown += Wake;
            pulse.Tick += delegate
            {
                Guarded(Draw);
            };
            pacer = new FramePacer(() => Guarded(Draw));
            native.Cover(true);
        }

        void Tell(NoticeKind kind, bool limit)
        {
            native.Cover(true);
            window.Tell(kind, limit, places.Bar);
        }

        public void Second()
        {
            Widget.Still = !motion.On;
            Guarded(pc.Second);
            if (!window.Visible && !pc.Pending)
                native.Cover(true);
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
                pc.Tick();
                window.Tick();
                bool moving = window.Frame();
                if (closed)
                    return;
                if (moving)
                    pacer.Ask();
                else if (!window.Visible && !pc.Pending)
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
            window.Dispose();
            kit.Dispose();
            foreach (var o in owned)
                o.Dispose();
        }
    }
}
