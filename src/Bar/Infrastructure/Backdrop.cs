using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Winfy.Bar.Application;

namespace Winfy.Bar.Infrastructure
{
    /// <summary>Papel de parede e janelas que passam atrás da barra.</summary>
    sealed class Backdrop : IBackdrop
    {
        static readonly string wallpaper = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Windows\Themes\TranscodedWallpaper"
        );

        public string Of(Rectangle area, IntPtr bar)
        {
            var text = new StringBuilder();
            uint me = GetCurrentProcessId();
            text.Append(File.GetLastWriteTimeUtc(wallpaper).Ticks);
            EnumWindows(
                (window, _) =>
                {
                    Rect r;
                    int cloaked;
                    uint process;
                    if (
                        window == bar
                        || !IsWindowVisible(window)
                        || IsIconic(window)
                        || !GetWindowRect(window, out r)
                        || !Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom).IntersectsWith(area)
                    )
                        return true;
                    if ((GetWindowLong(window, -20) & 0x20) != 0 || DwmGetWindowAttribute(window, 14, out cloaked, 4) == 0 && cloaked != 0)
                        return true; // só desenho por cima, ou em outra área de trabalho
                    GetWindowThreadProcessId(window, out process);
                    if (process != me)
                        text.Append(';')
                            .Append(window)
                            .Append(':')
                            .Append(r.Left)
                            .Append(',')
                            .Append(r.Top)
                            .Append(',')
                            .Append(r.Right)
                            .Append(',')
                            .Append(r.Bottom);
                    return true;
                },
                IntPtr.Zero
            );
            return text.ToString();
        }

        delegate bool Each(IntPtr window, IntPtr state);

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int Left,
                Top,
                Right,
                Bottom;
        }

        [DllImport("user32.dll")]
        static extern bool EnumWindows(Each each, IntPtr state);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentProcessId();

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    }
}
