using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Taskbar.Application;

namespace Winfy.Taskbar.Infrastructure
{
    sealed class WindowsTaskbar : ITaskbar
    {
        const int Lasting = 1000; // por quanto tempo valem as janelas internas e o monitor achados
        IntPtr start,
            tray,
            tasks;
        int foundAt;
        Rectangle trayBox,
            tasksBox,
            monitor;
        bool shown;
        IntPtr front;

        public IntPtr Handle { get; private set; }
        public bool Main { get; private set; }
        public Rectangle Area { get; private set; }
        public Rectangle Start { get; private set; }
        public string Spots { get; private set; }

        public WindowsTaskbar(IntPtr window)
        {
            Handle = window;
            Main = window == FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            Spots = "";
        }

        public bool Alive
        {
            get { return IsWindow(Handle); }
        }
        public bool Shown
        {
            get { return IsWindowVisible(Handle); }
        }
        public byte Alpha
        {
            get { return TaskbarGlass.AlphaOf(Handle); }
        }
        public Rectangle Monitor
        {
            get { return monitor; }
        }

        public bool Measure()
        {
            var area = On(Handle);
            if (area.Width <= 0 || area.Height <= 0)
                return false;
            if (monitor.IsEmpty || area != Area || Environment.TickCount - foundAt >= Lasting)
                Find(area);
            Area = area;
            Rectangle s = Inside(start),
                t = Inside(tray),
                k = Inside(tasks);
            if (Spots != "" && s == Start && t == trayBox && k == tasksBox)
                return true;
            Start = s;
            trayBox = t;
            tasksBox = k;
            Spots = s + ";" + t + ";" + k;
            return true;
        }

        void Find(Rectangle area)
        {
            foundAt = Environment.TickCount;
            monitor = Screen.FromRectangle(area).Bounds;
            start = FindWindowEx(Handle, IntPtr.Zero, "Start", null);
            tray = FindWindowEx(Handle, IntPtr.Zero, "TrayNotifyWnd", null);
            IntPtr rebar = FindWindowEx(Handle, IntPtr.Zero, "ReBarWindow32", null);
            tasks = rebar == IntPtr.Zero ? rebar : FindWindowEx(rebar, IntPtr.Zero, "MSTaskSwWClass", null);
        }

        public bool Stirred()
        {
            var oldArea = Area;
            string oldSpots = Spots;
            bool wasShown = shown;
            var oldFront = front;
            if (!Measure())
                return true;
            shown = Shown;
            var part = Start.IsEmpty ? new Rectangle(Point.Empty, Area.Size) : Start; // entre as ilhas aparece a janela de trás
            front = GetAncestor(WindowFromPoint(new Point(Area.X + part.X + part.Width / 2, Area.Y + part.Y + part.Height / 2)), 2);
            return Area != oldArea || !ReferenceEquals(Spots, oldSpots) || shown != wasShown || front != oldFront;
        }

        public bool Owns(IntPtr window)
        {
            return window == start || window == tray || window == tasks;
        }

        public bool OnTop(Rectangle part)
        {
            var at = new Point(Area.X + part.Left + 4, Area.Y + part.Top + part.Height / 2);
            return GetAncestor(WindowFromPoint(at), 2) == Handle;
        }

        // Lugar de uma janela em relação à barra.
        Rectangle Inside(IntPtr window)
        {
            var r = window == IntPtr.Zero ? Rectangle.Empty : On(window);
            if (r.Width <= 0)
                return Rectangle.Empty;
            r.Offset(-Area.X, -Area.Y);
            return r;
        }

        static Rectangle On(IntPtr window)
        {
            Edges r;
            return GetWindowRect(window, out r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Rectangle.Empty;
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
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Edges rect);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);

        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr window, uint kind);
    }
}
