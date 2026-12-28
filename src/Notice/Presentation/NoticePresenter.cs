using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Notice.Application;
using Winfy.Notice.Infrastructure;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Notice.Presentation
{
    /// <summary>Junta o serviço, a janela e o relógio de quadros, que só anda com o aviso na tela.</summary>
    sealed class NoticePresenter : IDisposable
    {
        readonly Runner run;
        readonly PaintKit kit;
        readonly WindowsNotice native;
        readonly WmiBrightnessEvents lights;
        readonly CoreAudioVolume sound;
        readonly NoticeService pc;
        readonly NoticeWindow window;
        readonly Timer pulse = new Timer { Interval = 60 };
        readonly FramePacer pacer;
        readonly Action<Exception> broken;
        bool closed,
            drawing;

        public NoticePresenter(TrayLook look, Action<Exception> onError, Action<Exception> onBroken)
        {
            broken = onBroken;
            run = new Runner(onError);
            kit = new PaintKit(look);
            native = new WindowsNotice();
            lights = new WmiBrightnessEvents();
            sound = new CoreAudioVolume();
            pc = new NoticeService(sound, new WmiBrightness(), lights, native, new VolumeKeys(), run);
            window = new NoticeWindow(kit, () => run.Now, Wake, pc);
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
            var bar = FindWindow("Shell_TrayWnd", null);
            Rect r;
            var screen = Screen.PrimaryScreen.Bounds;
            int bottom = screen.Bottom - 48;
            float k = 1;
            if (GetWindowRect(bar, out r) && r.Right > r.Left)
            {
                screen = Screen.FromHandle(bar).Bounds;
                k = (r.Bottom - r.Top) / 48f;
                bottom = Math.Min(r.Top, screen.Bottom);
            }
            window.Tell(kind, limit, screen, bottom, k);
        }

        public void Second()
        {
            Widget.Still = !Motion();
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

        static bool Motion()
        {
            bool on = true;
            SystemParametersInfo(0x1042, 0, ref on, 0);
            return on;
        }

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            pulse.Dispose();
            pacer.Dispose();
            native.Dispose();
            lights.Dispose();
            sound.Dispose();
            window.Dispose();
            kit.Dispose();
            run.Dispose();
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
        static extern IntPtr FindWindow(string type, string title);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(int action, int value, [MarshalAs(UnmanagedType.Bool)] ref bool result, int flags);
    }
}
