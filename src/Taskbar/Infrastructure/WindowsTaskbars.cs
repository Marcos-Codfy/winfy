using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Winfy.Taskbar.Application;

namespace Winfy.Taskbar.Infrastructure
{
    sealed class WindowsTaskbars : ITaskbars
    {
        const int Young = 45000;

        public IEnumerable<IntPtr> All
        {
            get { return TaskbarGlass.Bars(); }
        }

        static IntPtr Main
        {
            get { return FindWindow("Shell_TrayWnd", null); }
        }

        public bool MainShown
        {
            get { return IsWindowVisible(Main); }
        }

        public bool MainIsNew
        {
            get
            {
                uint id;
                GetWindowThreadProcessId(Main, out id);
                try
                {
                    using (var p = Process.GetProcessById((int)id))
                        return (DateTime.Now - p.StartTime).TotalMilliseconds < Young;
                }
                catch (ArgumentException)
                {
                    return false;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
                catch (Win32Exception)
                {
                    return false;
                }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string type, string title);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    }
}
