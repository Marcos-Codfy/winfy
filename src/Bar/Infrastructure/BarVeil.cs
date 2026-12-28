using System;
using System.Runtime.InteropServices;

namespace Winfy.Bar.Infrastructure
{
    /// <summary>Some com a barra por um instante, para ler o que está atrás. Quem olha não percebe: o vidro do Winfy está na frente.</summary>
    sealed class BarVeil : IDisposable
    {
        const int Layered = 0x80000;
        readonly IntPtr bar;
        readonly int style;
        readonly byte alpha;

        public BarVeil(IntPtr bar)
        {
            this.bar = bar;
            style = GetWindowLong(bar, -20);
            uint key,
                flags;
            byte a;
            alpha =
                (style & Layered) != 0 && GetLayeredWindowAttributes(bar, out key, out a, out flags) && (flags & 2) != 0 ? a : (byte)255;
            if ((style & Layered) == 0)
                SetWindowLong(bar, -20, style | Layered);
            SetLayeredWindowAttributes(bar, 0, 0, 2);
        }

        public void Dispose()
        {
            SetLayeredWindowAttributes(bar, 0, alpha, 2);
            if ((style & Layered) == 0)
                SetWindowLong(bar, -20, style);
        }

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);

        [DllImport("user32.dll")]
        static extern bool GetLayeredWindowAttributes(IntPtr window, out uint key, out byte alpha, out uint flags);
    }
}
