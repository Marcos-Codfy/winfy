using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Ícone de um arquivo ou aplicativo em alta resolução, com transparência.</summary>
    static class ItemImage
    {
        const int IconOnly = 4;

        /// <param name="name">Caminho do arquivo ou "shell:AppsFolder\ID" para apps da Loja.</param>
        public static byte[] Png(string name, int size)
        {
            Guid iid = typeof(IShellItemImageFactory).GUID;
            IShellItemImageFactory factory;
            if (SHCreateItemFromParsingName(name, IntPtr.Zero, ref iid, out factory) != 0)
                return null;
            IntPtr handle = IntPtr.Zero;
            try
            {
                if (factory.GetImage(new Size(size, size), IconOnly, out handle) != 0)
                    return null;
                BitmapInfo info;
                if (
                    GetObject(handle, Marshal.SizeOf(typeof(BitmapInfo)), out info) == 0
                    || info.bitsPixel != 32
                    || info.bits == IntPtr.Zero
                )
                    return null;
                int bytes = info.width * info.height * 4;
                var pixels = new byte[bytes];
                // GetDIBits com altura negativa entrega as linhas sempre de cima para baixo.
                var header = new BitmapHeader
                {
                    size = 40,
                    width = info.width,
                    height = -info.height,
                    planes = 1,
                    bitCount = 32,
                };
                IntPtr dc = GetDC(IntPtr.Zero);
                try
                {
                    if (GetDIBits(dc, handle, 0, (uint)info.height, pixels, ref header, 0) == 0)
                        return null;
                }
                finally
                {
                    ReleaseDC(IntPtr.Zero, dc);
                }
                using (var bitmap = new Bitmap(info.width, info.height, PixelFormat.Format32bppPArgb))
                using (var ms = new MemoryStream())
                {
                    var data = bitmap.LockBits(
                        new Rectangle(0, 0, info.width, info.height),
                        ImageLockMode.WriteOnly,
                        PixelFormat.Format32bppPArgb
                    );
                    Marshal.Copy(pixels, 0, data.Scan0, bytes);
                    bitmap.UnlockBits(data);
                    bitmap.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
            finally
            {
                if (handle != IntPtr.Zero)
                    DeleteObject(handle);
                Marshal.ReleaseComObject(factory);
            }
        }

        [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(Size size, int flags, out IntPtr bitmap);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo
        {
            public int type,
                width,
                height,
                widthBytes;
            public short planes,
                bitsPixel;
            public IntPtr bits;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            public uint size;
            public int width,
                height;
            public short planes,
                bitCount;
            public uint compression,
                imageSize;
            public int x,
                y;
            public uint used,
                important,
                extra;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string name, IntPtr context, ref Guid iid, out IShellItemImageFactory item);

        [DllImport("gdi32.dll")]
        static extern int GetObject(IntPtr handle, int size, out BitmapInfo info);

        [DllImport("gdi32.dll")]
        static extern int GetDIBits(IntPtr dc, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapHeader header, uint usage);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr handle);

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr window, IntPtr dc);

        /// <summary>Ícone real do item, em PNG de 48 px, para a prévia.</summary>
        public static byte[] CurrentPng(string path)
        {
            var info = new FileInfoNative();
            if (SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info), 0x4000) == IntPtr.Zero)
                return null;
            Guid iid = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
            IntPtr list;
            if (SHGetImageList(2, ref iid, out list) != 0)
                return null;
            IntPtr handle = ImageList_GetIcon(list, info.index, 1);
            Marshal.Release(list);
            if (handle == IntPtr.Zero)
                return null;
            try
            {
                using (var icon = Icon.FromHandle(handle))
                using (var bitmap = icon.ToBitmap())
                using (var ms = new MemoryStream())
                {
                    bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    return ms.ToArray();
                }
            }
            finally
            {
                DestroyIcon(handle);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FileInfoNative
        {
            public IntPtr icon;
            public int index;
            public uint attributes;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string name;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string type;
        }

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr handle);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfo(string path, uint attributes, ref FileInfoNative info, uint size, uint flags);

        [DllImport("shell32.dll")]
        static extern int SHGetImageList(int size, ref Guid iid, out IntPtr list);

        [DllImport("comctl32.dll")]
        static extern IntPtr ImageList_GetIcon(IntPtr list, int index, uint flags);
    }
}
