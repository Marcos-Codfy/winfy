using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Desktop.Application;
using Winfy.Desktop.Domain;

namespace Winfy.Desktop.Infrastructure
{
    sealed class WindowsPlaces : IPlaces
    {
        const int BarHeight = 48; // em 100%

        public Spot Bar
        {
            get
            {
                IntPtr bar = FindWindow("Shell_TrayWnd", null);
                Edges r;
                bool found = GetWindowRect(bar, out r) && r.Right > r.Left;
                var screen = found ? Screen.FromHandle(bar).Bounds : Screen.PrimaryScreen.Bounds;
                return new Spot
                {
                    At = new Point(screen.Left + screen.Width / 2, found ? Math.Min(r.Top, screen.Bottom) : screen.Bottom - BarHeight),
                    Screen = screen,
                    Scale = found ? (r.Bottom - r.Top) / (float)BarHeight : 1,
                };
            }
        }

        public Spot Pointer
        {
            get
            {
                var at = Cursor.Position;
                uint x,
                    y;
                return new Spot
                {
                    At = at,
                    Screen = Screen.FromPoint(at).Bounds,
                    Scale = GetDpiForMonitor(MonitorFromPoint(at, 2), 0, out x, out y) == 0 ? x / 96f : 1,
                };
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Edges
        {
            public int Left,
                Top,
                Right,
                Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string type, string title);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Edges rect);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Point at, int flags);

        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
    }
}
