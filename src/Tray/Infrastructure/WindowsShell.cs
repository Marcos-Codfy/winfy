using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    sealed class WindowsShell : IShell
    {
        const byte Win = 0x5B,
            Shift = 0x10,
            Space = 0x20;

        public void Open(ShellTarget target)
        {
            switch (target)
            {
                case ShellTarget.Notifications:
                    Keys(Win, (byte)'N');
                    break;
                case ShellTarget.NextLanguage:
                    Keys(Win, Space);
                    break;
                case ShellTarget.Screenshot:
                    Keys(Win, Shift, (byte)'S');
                    break;
                case ShellTarget.TaskManager:
                    Start("taskmgr.exe");
                    break;
                case ShellTarget.Stopwatch:
                    Start("ms-clock:");
                    break;
                case ShellTarget.Settings:
                    Start("ms-settings:");
                    break;
                case ShellTarget.NightLight:
                    Start("ms-settings:nightlight");
                    break;
                case ShellTarget.EnergySaver:
                    Start("ms-settings:batterysaver");
                    break;
                case ShellTarget.Sound:
                    Start("ms-settings:sound");
                    break;
                case ShellTarget.Bluetooth:
                    Start("ms-settings:bluetooth");
                    break;
                case ShellTarget.Wifi:
                    Start("ms-settings:network-wifi");
                    break;
                case ShellTarget.Location:
                    Start("ms-settings:privacy-location");
                    break;
                case ShellTarget.TrayIcons:
                    Start("ms-settings:taskbar");
                    break;
            }
        }

        static void Start(string what)
        {
            using (Process.Start(new ProcessStartInfo(what) { UseShellExecute = true })) { }
        }

        static void Keys(params byte[] keys)
        {
            foreach (byte k in keys)
                keybd_event(k, 0, 0, UIntPtr.Zero);
            foreach (byte k in keys.Reverse())
                keybd_event(k, 0, 2, UIntPtr.Zero);
        }

        [DllImport("user32.dll")]
        static extern void keybd_event(byte key, byte scan, int flags, UIntPtr extra);
    }
}
