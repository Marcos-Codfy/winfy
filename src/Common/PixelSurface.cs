using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Winfy.Common
{
    /// <summary>Imagem que o Windows e o Winfy enxergam na mesma memória: desenhar nela não custa cópia.</summary>
    sealed class PixelSurface : IDisposable
    {
        readonly IntPtr bitmap,
            before;

        /// <summary>Contexto de desenho do Windows com a imagem selecionada.</summary>
        public IntPtr Context { get; private set; }

        /// <summary>Primeiro ponto da imagem, 32 bits por ponto, de cima para baixo.</summary>
        public readonly IntPtr Bits;
        public readonly Size Size;

        /// <summary>A mesma memória, para os desenhos do .NET. Transparência já multiplicada.</summary>
        public readonly Bitmap Image;

        public PixelSurface(Size size)
        {
            Size = size;
            var info = new BitmapInfo
            {
                Size = 40,
                Width = size.Width,
                Height = -size.Height,
                Planes = 1,
                Bits = 32,
            };
            IntPtr screen = GetDC(IntPtr.Zero);
            Context = CreateCompatibleDC(screen);
            bitmap = CreateDIBSection(screen, ref info, 0, out Bits, IntPtr.Zero, 0);
            ReleaseDC(IntPtr.Zero, screen);
            if (bitmap == IntPtr.Zero)
            {
                DeleteDC(Context);
                throw new OutOfMemoryException("Sem memória para uma imagem de " + size.Width + " x " + size.Height + ".");
            }
            before = SelectObject(Context, bitmap);
            Image = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, Bits);
        }

        /// <summary>Espera o Windows terminar o que ainda estiver desenhando. Chamar antes de ler ou mostrar.</summary>
        public void Flush()
        {
            GdiFlush();
        }

        /// <summary>Mostra a imagem em uma janela com transparência por ponto.</summary>
        public void Show(IntPtr window, Point at, byte alpha)
        {
            Flush();
            Point from = Point.Empty;
            Size size = Size;
            var blend = new Blend { Alpha = alpha, Format = 1 };
            UpdateLayeredWindow(window, IntPtr.Zero, ref at, ref size, Context, ref from, 0, ref blend, 2);
        }

        public void Dispose()
        {
            if (Context == IntPtr.Zero)
                return;
            Image.Dispose();
            SelectObject(Context, before);
            DeleteObject(bitmap);
            DeleteDC(Context);
            Context = IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo
        {
            public int Size,
                Width,
                Height;
            public short Planes,
                Bits;
            public int Compression,
                ImageSize,
                X,
                Y,
                Used,
                Important,
                Color;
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

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr item);

        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern bool GdiFlush();
    }
}
