using System;
using System.Runtime.InteropServices;
using Winfy.Desktop.Application;

namespace Winfy.Desktop.Infrastructure
{
    sealed class WindowsFocus : IFocus
    {
        public IntPtr Front
        {
            get { return GetForegroundWindow(); }
        }

        public void Give(IntPtr window)
        {
            if (IsWindow(window))
                SetForegroundWindow(window);
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);
    }
}
