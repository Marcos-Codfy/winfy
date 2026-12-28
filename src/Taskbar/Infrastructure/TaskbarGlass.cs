using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Transparência da barra de tarefas. Vale até o Explorer reiniciar; por isso é refeita a cada login.</summary>
    static class TaskbarGlass
    {
        const int ExStyle = -20,
            Layered = 0x80000;

        public static void Set(byte alpha)
        {
            foreach (IntPtr bar in Bars())
                Set(bar, alpha);
        }

        public static void Set(IntPtr bar, byte alpha)
        {
            int style = GetWindowLong(bar, ExStyle);
            if (alpha == 255)
            {
                if ((style & Layered) == 0)
                    return;
                SetLayeredWindowAttributes(bar, 0, 255, 2);
                SetWindowLong(bar, ExStyle, style & ~Layered);
                return;
            }
            SetWindowLong(bar, ExStyle, style | Layered);
            SetLayeredWindowAttributes(bar, 0, alpha, 2);
        }

        /// <summary>Transparência que a barra tem agora.</summary>
        public static byte AlphaOf(IntPtr bar)
        {
            uint key,
                flags;
            byte alpha;
            return
                (GetWindowLong(bar, ExStyle) & Layered) != 0
                && GetLayeredWindowAttributes(bar, out key, out alpha, out flags)
                && (flags & 2) != 0
                ? alpha
                : (byte)255;
        }

        /// <summary>Refaz a transparência gravada, se a barra a perdeu.</summary>
        public static void SetFrom(string file)
        {
            byte alpha;
            if (
                File.Exists(file)
                && byte.TryParse(File.ReadAllText(file), out alpha)
                && alpha < 255
                && Bars().Any(b => (GetWindowLong(b, ExStyle) & Layered) == 0)
            )
                Set(alpha);
        }

        public static byte AlphaIn(string file)
        {
            byte alpha;
            return File.Exists(file) && byte.TryParse(File.ReadAllText(file), out alpha) ? alpha : (byte)255;
        }

        /// <summary>Se o Winfy foi encerrado no instante em que escondia a barra para ler o fundo, ela volta a aparecer.</summary>
        public static void Repair(string file)
        {
            foreach (IntPtr bar in Bars())
            {
                uint key,
                    flags;
                byte alpha;
                if (GetLayeredWindowAttributes(bar, out key, out alpha, out flags) && (flags & 2) != 0 && alpha < 60)
                {
                    Set(AlphaIn(file));
                    return;
                }
            }
        }

        /// <summary>No login: espera a barra aparecer, aplica e encerra. As dos outros monitores surgem depois.</summary>
        public static void AtLogin(string file)
        {
            byte alpha;
            if (!File.Exists(file) || !byte.TryParse(File.ReadAllText(file), out alpha))
                return;
            for (int i = 0; i < 15; i++)
            {
                Set(alpha);
                Thread.Sleep(3000);
            }
        }

        public static IEnumerable<IntPtr> Bars()
        {
            foreach (string name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
                for (
                    IntPtr w = FindWindowEx(IntPtr.Zero, IntPtr.Zero, name, null);
                    w != IntPtr.Zero;
                    w = FindWindowEx(IntPtr.Zero, w, name, null)
                )
                    yield return w;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        static extern bool GetLayeredWindowAttributes(IntPtr window, out uint key, out byte alpha, out uint flags);

        [DllImport("user32.dll")]
        static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);
    }
}
