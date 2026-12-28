using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Winfy.Taskbar.Domain;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>Imagens das duas janelas que dão acabamento à barra: uma por dentro dela e outra em volta.</summary>
    sealed class LayerCanvas
    {
        int[] inside = new int[0],
            outside = new int[0];
        Size size;
        int top;

        /// <param name="above">Quanto a imagem de fora começa acima da barra.</param>
        public void Clear(Size bar, int above)
        {
            if (bar != size || above != top)
            {
                size = bar;
                top = above;
                inside = new int[size.Width * size.Height];
                outside = new int[size.Width * (size.Height + top)];
                return;
            }
            Array.Clear(inside, 0, inside.Length);
            Array.Clear(outside, 0, outside.Length);
        }

        public void Island(IslandShape shape, Rectangle r, Color left, Color right, double opacity, bool light)
        {
            shape.Draw(r, inside, outside, size.Width, size.Height, top, left, right, opacity, light);
        }

        public void SendAround(IntPtr window, Point bar)
        {
            Send(window, outside, new Size(size.Width, size.Height + top), new Point(bar.X, bar.Y - top), null, Rectangle.Empty);
        }

        /// <param name="art">Ícone do botão Iniciar, ou nulo.</param>
        public void SendInside(IntPtr window, Bitmap art, Rectangle button)
        {
            int side = (int)Math.Round(button.Height * 38 / 48.0);
            var place = new Rectangle(button.Left + (button.Width - side) / 2, button.Top + (button.Height - side) / 2, side, side);
            Send(window, inside, size, Point.Empty, button.IsEmpty ? null : art, place);
        }

        static void Send(IntPtr window, int[] pixels, Size size, Point at, Bitmap art, Rectangle place)
        {
            using (var picture = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                var data = picture.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                picture.UnlockBits(data);
                if (art != null)
                    using (var g = Graphics.FromImage(picture))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(art, place);
                    }
                IntPtr screen = GetDC(IntPtr.Zero),
                    memory = CreateCompatibleDC(screen),
                    bitmap = picture.GetHbitmap(Color.FromArgb(0)),
                    old = SelectObject(memory, bitmap);
                try
                {
                    var from = Point.Empty;
                    var blend = new Blend { Alpha = 255, Format = 1 };
                    UpdateLayeredWindow(window, screen, ref at, ref size, memory, ref from, 0, ref blend, 2);
                }
                finally
                {
                    SelectObject(memory, old);
                    DeleteObject(bitmap);
                    DeleteDC(memory);
                    ReleaseDC(IntPtr.Zero, screen);
                }
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend
        {
            public byte Op,
                Flags,
                Alpha,
                Format;
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindow(
            IntPtr window,
            IntPtr screen,
            ref Point at,
            ref Size size,
            IntPtr source,
            ref Point from,
            uint key,
            ref Blend blend,
            uint flags
        );

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr item);
    }
}
