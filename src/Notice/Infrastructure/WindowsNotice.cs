using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Winfy.Desktop.Infrastructure;
using Winfy.Notice.Application;

namespace Winfy.Notice.Infrastructure
{
    /// <summary>
    /// Aviso de volume e brilho do Windows: uma janela do Explorer, sempre a mesma. Para escondê-la basta um recorte vazio,
    /// que sai quando o Winfy fecha. A classe é dividida com o Alt+Tab, então só vale a janela pequena, centralizada e sem foco.
    /// </summary>
    sealed class WindowsNotice : INativeNotice
    {
        const string Class = "XamlExplorerHostIslandWindow";
        const int NoActivate = 0x8000000,
            ToolWindow = 0x80;
        WinEvents events;
        IntPtr taskbar,
            window;
        bool cover;

        public event Action Shown = delegate { };

        public WindowsNotice()
        {
            Follow();
            window = Search();
        }

        // Os avisos valem para um Explorer só: se ele reiniciar, é preciso pedir ao novo.
        void Follow()
        {
            var now = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (now == IntPtr.Zero || now == taskbar)
                return;
            taskbar = now;
            if (events != null)
                events.Dispose();
            events = new WinEvents(See).WatchProcessOf(now, WinEvents.Shown);
        }

        void See(IntPtr w)
        {
            if (w != window && !IsClass(w) || !IsNotice(w))
                return;
            window = w;
            if (cover)
                Cut(w, true);
            Shown();
        }

        public bool Visible
        {
            get { return window != IntPtr.Zero && IsWindowVisible(window) && IsNotice(window); }
        }
        public NoticeKind Kind
        {
            get
            {
                Rect r;
                if (!GetWindowRect(window, out r))
                    return NoticeKind.Other;
                double wide = (r.Right - r.Left) / Scale(r);
                return wide > 215 && wide < 255 ? NoticeKind.Volume
                    : wide > 150 && wide < 190 ? NoticeKind.Brightness
                    : NoticeKind.Other;
            }
        }

        public void Cover(bool on)
        {
            cover = on;
            Follow();
            if (window == IntPtr.Zero || !IsWindow(window))
                window = Search();
            if (window != IntPtr.Zero)
                Cut(window, on);
        }

        public void Dispose()
        {
            if (events != null)
                events.Dispose();
            Release();
        }

        /// <summary>Devolve o aviso do Windows, mesmo depois de o Winfy ser encerrado à força.</summary>
        public static void Release()
        {
            Each(w =>
            {
                if (IsNotice(w))
                    Cut(w, false);
                return false;
            });
        }

        static IntPtr Search()
        {
            return Each(IsNotice);
        }

        static IntPtr Each(Func<IntPtr, bool> found)
        {
            for (
                IntPtr w = FindWindowEx(IntPtr.Zero, IntPtr.Zero, Class, null);
                w != IntPtr.Zero;
                w = FindWindowEx(IntPtr.Zero, w, Class, null)
            )
                if (found(w))
                    return w;
            return IntPtr.Zero;
        }

        static bool IsClass(IntPtr w)
        {
            var s = new StringBuilder(64);
            GetClassName(w, s, 64);
            return s.ToString() == Class;
        }

        static bool IsNotice(IntPtr w)
        {
            Rect r;
            if ((GetWindowLong(w, -20) & (NoActivate | ToolWindow)) != (NoActivate | ToolWindow) || !GetWindowRect(w, out r))
                return false;
            var screen = Screen.FromRectangle(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom)).Bounds;
            double k = Scale(r);
            return r.Bottom - r.Top < 90 * k
                && r.Bottom - r.Top > 30 * k
                && r.Right - r.Left < 420 * k
                && Math.Abs((r.Left + r.Right) / 2 - (screen.Left + screen.Right) / 2) <= 6 * k;
        }

        static double Scale(Rect r)
        {
            return Math.Max(1, GetDpiForPoint(new Point((r.Left + r.Right) / 2, r.Top)) / 96.0);
        }

        static uint GetDpiForPoint(Point p)
        {
            uint x,
                y;
            return GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out x, out y) == 0 ? x : 96;
        }

        // Refazer um recorte igual obrigaria o Explorer a se redesenhar a cada segundo.
        static void Cut(IntPtr w, bool on)
        {
            const int Empty = 1;
            Rect box;
            if (on && GetWindowRgnBox(w, out box) == Empty)
                return;
            SetWindowRgn(w, on ? CreateRectRgn(0, 0, 0, 0) : IntPtr.Zero, true);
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
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int size);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);

        [DllImport("user32.dll")]
        static extern int GetWindowRgnBox(IntPtr window, out Rect box);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Point p, int flags);

        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
    }
}
