using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Bar.Domain;
using Winfy.Common;

namespace Winfy.Bar.Infrastructure
{
    /// <summary>Uma foto da barra de tarefas com os ícones já separados do fundo.</summary>
    sealed class BarShot : IDisposable
    {
        readonly IntPtr bar;
        PixelSurface surface;
        Size size;
        int[] shot,
            icons;

        public BarShot(IntPtr bar)
        {
            this.bar = bar;
        }

        /// <param name="areas">Áreas com ícones, em coordenadas da barra.</param>
        /// <returns>Imagem do tamanho da barra, que vale até a próxima foto. Nulo se nada mudou ou não deu para fotografar.</returns>
        public int[] Take(Rectangle[] areas, out Size barSize)
        {
            Rect r;
            barSize = Size.Empty;
            if (areas.Length == 0 || !GetWindowRect(bar, out r))
                return null;
            var now = new Size(r.Right - r.Left, r.Bottom - r.Top);
            if (now.Width <= 0 || now.Height <= 0)
                return null;
            if (now != size || surface == null)
                Prepare(now);
            barSize = now;
            var whole = new Rectangle(Point.Empty, now);
            areas = areas.Select(a => Rectangle.Intersect(a, whole)).Where(a => a.Width > 0 && a.Height > 0).ToArray();
            if (areas.Length == 0 || !PrintWindow(bar, surface.Context, 2))
                return null;
            surface.Flush();
            Marshal.Copy(surface.Bits, shot, 0, shot.Length);
            return !areas.All(Blank) && IconMatte.Cut(shot, now.Width, areas, icons) ? icons : null;
        }

        // Com a tela bloqueada o Windows devolve a imagem toda preta: vale a anterior.
        bool Blank(Rectangle a)
        {
            int y = a.Top + a.Height / 2;
            for (int x = a.Left; x < a.Right; x += 3)
                if ((shot[y * size.Width + x] & 0xFFFFFF) != 0)
                    return false;
            return true;
        }

        void Prepare(Size now)
        {
            Dispose();
            surface = new PixelSurface(now);
            shot = new int[now.Width * now.Height];
            icons = new int[shot.Length];
            size = now;
        }

        public void Dispose()
        {
            if (surface != null)
                surface.Dispose();
            surface = null;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int Left,
                Top,
                Right,
                Bottom;
        }

        [DllImport("user32.dll")]
        static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);
    }
}
