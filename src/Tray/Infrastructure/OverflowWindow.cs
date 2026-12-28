using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// A janela em que o Windows mostra os ícones ocultos. Com o véu ela fica totalmente transparente e não recebe cliques,
    /// mas continua sendo desenhada, então pode ser lida sem nunca aparecer na tela.
    /// </summary>
    sealed class OverflowWindow
    {
        const int ExStyle = -20,
            Veil = 0x80000 | 0x20; // com transparência e atravessada pelo ponteiro
        IntPtr veiled;

        public static IntPtr Handle
        {
            get { return FindWindow("TopLevelWindowForOverflowXamlIsland", null); }
        }
        public static bool Visible
        {
            get { return IsWindowVisible(Handle); }
        }
        IntPtr user;

        /// <summary>Anota a janela em uso.</summary>
        public void Mark()
        {
            user = GetForegroundWindow();
        }

        /// <summary>
        /// Devolve o foco à janela anotada, e a lista se fecha sozinha. Fechar pela seta deixaria o foco nela,
        /// com a dica "Mostrar ícones ocultos" parada na tela.
        /// </summary>
        public void GiveBack()
        {
            if (HasFocus() && user != IntPtr.Zero && user != Handle && IsWindowVisible(user))
                SetForegroundWindow(user);
        }

        /// <summary>O foco está com a lista, ou com a barra logo depois que a lista fecha.</summary>
        public static bool HasFocus()
        {
            IntPtr front = GetForegroundWindow();
            return front == IntPtr.Zero || front == Handle || front == FindWindow("Shell_TrayWnd", null);
        }

        public bool Veiled
        {
            get { return veiled != IntPtr.Zero && veiled == Handle; }
        }

        /// <summary>O Winfy fechou no meio de uma leitura e a janela ficou transparente: assume o véu para poder tirá-lo.</summary>
        public void Adopt()
        {
            IntPtr w = Handle;
            if (w != IntPtr.Zero && (GetWindowLong(w, ExStyle) & 0x80000) != 0)
                veiled = w;
        }

        public void Cover()
        {
            IntPtr w = Handle;
            if (w == IntPtr.Zero || Veiled)
                return;
            SetWindowLong(w, ExStyle, GetWindowLong(w, ExStyle) | Veil);
            SetLayeredWindowAttributes(w, 0, 0, 2);
            veiled = w;
        }

        public void Uncover()
        {
            if (Veiled)
            {
                SetLayeredWindowAttributes(veiled, 0, 255, 2);
                SetWindowLong(veiled, ExStyle, GetWindowLong(veiled, ExStyle) & ~Veil);
            }
            veiled = IntPtr.Zero;
        }

        /// <summary>Espera a lista terminar de deslizar e devolve a imagem dela. Nulo se ela fechar antes.</summary>
        public int[] Picture(out Rectangle area)
        {
            int[] last = null;
            area = Rectangle.Empty;
            int still = 0;
            for (int i = 0; i < 45 && Visible; i++)
            {
                Rectangle now = Place();
                int[] shot = Read(now);
                bool drawn = shot != null && shot.Any(p => p != shot[0]);
                still = drawn && last != null && now == area && shot.SequenceEqual(last) ? still + 1 : 0;
                area = now;
                last = drawn ? shot : null;
                if (still == 2)
                    return last;
                Thread.Sleep(16);
            }
            return Visible ? last : null;
        }

        static Rectangle Place()
        {
            Edges r;
            GetWindowRect(Handle, out r);
            return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        static int[] Read(Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0)
                return null;
            using (var shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(shot))
                {
                    IntPtr dc = g.GetHdc();
                    try
                    {
                        if (!PrintWindow(Handle, dc, 2))
                            return null;
                    }
                    finally
                    {
                        g.ReleaseHdc(dc);
                    }
                }
                var data = shot.LockBits(new Rectangle(Point.Empty, area.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                var pixels = new int[area.Width * area.Height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                shot.UnlockBits(data);
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] &= 0xFFFFFF;
                return pixels;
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
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Edges r);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        static extern bool SetLayeredWindowAttributes(IntPtr window, int key, byte alpha, int flags);

        [DllImport("user32.dll")]
        static extern bool PrintWindow(IntPtr window, IntPtr dc, int flags);
    }
}
