using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Winfy.Desktop.Application;

namespace Winfy.Desktop.Infrastructure
{
    sealed class WindowsPointer : IPointer
    {
        const int Left = 1,
            Right = 2,
            Move = 1;

        public Point? At
        {
            get
            {
                Point p;
                return GetCursorPos(out p) ? p : (Point?)null;
            }
        }

        public bool LeftDown
        {
            get { return GetAsyncKeyState(Left) < 0; }
        }

        public bool Holding
        {
            get { return LeftDown || GetAsyncKeyState(Right) < 0; }
        }

        public void Nudge()
        {
            mouse_event(Move, 1, 0, 0, UIntPtr.Zero);
            mouse_event(Move, -1, 0, 0, UIntPtr.Zero);
        }

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Point p);

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        static extern void mouse_event(int flags, int x, int y, int data, UIntPtr extra);
    }
}
