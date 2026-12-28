using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Winfy.Taskbar.Domain;
using Winfy.Tray.Domain;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Recorte da barra do Windows em ilhas. Só aparece o que está dentro delas.</summary>
    sealed class BarCut : IDisposable
    {
        readonly IntPtr bar;
        string cut = "ainda não conferido";
        Rectangle box;

        public BarCut(IntPtr bar)
        {
            this.bar = bar;
        }

        public bool Done
        {
            get { return cut != ""; }
        }

        /// <param name="pill">Pontas redondas, iguais às do vidro que fica por cima.</param>
        public void Apply(Rectangle[] islands, bool pill, IslandShape shape)
        {
            string want = islands.Length == 0 ? "" : string.Join(";", islands) + (pill ? " vidro" : "");
            if (want == cut)
                return;
            IntPtr region = Region(islands, pill, shape);
            if (SetWindowRgn(bar, region, true) == 0)
            {
                if (region != IntPtr.Zero)
                    DeleteObject(region);
                return;
            } // aceito, o recorte passa a ser do Windows
            cut = want;
            box = Box();
        }

        /// <summary>O Explorer pode trocar o recorte, por exemplo ao mudar a resolução: nesse caso, refaz.</summary>
        public void Check()
        {
            if (cut != "" && (box.IsEmpty || Box() != box))
                cut = "refazer";
        }

        static IntPtr Region(Rectangle[] islands, bool pill, IslandShape shape)
        {
            Func<Rectangle, int, int> indent = (r, y) => pill ? GlassLens.PillIndent(r.Height, y - r.Top) : shape.Indent(r, y);
            IntPtr region = IntPtr.Zero;
            foreach (var r in islands)
                for (int y = r.Top, end; y < r.Bottom; y = end)
                {
                    int left = indent(r, y);
                    for (end = y + 1; end < r.Bottom && indent(r, end) == left; end++) { }
                    IntPtr rows = CreateRectRgn(r.Left + left, y, r.Right - left, end);
                    if (region == IntPtr.Zero)
                    {
                        region = rows;
                        continue;
                    }
                    CombineRgn(region, region, rows, 2);
                    DeleteObject(rows);
                }
            return region;
        }

        Rectangle Box()
        {
            Rect r;
            return GetWindowRgnBox(bar, out r) == 0 ? Rectangle.Empty : Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        }

        /// <summary>Tira o recorte de todas as barras, mesmo sem o processo de segundo plano.</summary>
        public static void RemoveAll()
        {
            foreach (var bar in TaskbarGlass.Bars())
                SetWindowRgn(bar, IntPtr.Zero, true);
        }

        public void Dispose()
        {
            if (cut != "" && IsWindow(bar))
                SetWindowRgn(bar, IntPtr.Zero, true);
            cut = "";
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
        static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);

        [DllImport("user32.dll")]
        static extern int GetWindowRgnBox(IntPtr window, out Rect box);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

        [DllImport("gdi32.dll")]
        static extern int CombineRgn(IntPtr into, IntPtr a, IntPtr b, int mode);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr item);
    }
}
