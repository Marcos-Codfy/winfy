using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Winfy.Bar.Domain;

namespace Winfy.Bar.Presentation
{
    /// <summary>Troca o ícone original do botão Iniciar pelo do tema na imagem da barra, seguindo a posição real do botão nela.</summary>
    sealed class StartSwap
    {
        Bitmap art;
        int[] pixels;
        int side;
        Rectangle button;

        /// <param name="image">Nulo mantém o original.</param>
        /// <param name="place">Onde o botão deve estar, em coordenadas da barra.</param>
        public void Set(Bitmap image, Rectangle place)
        {
            button = place;
            int size = (int)Math.Round(place.Height * 38 / 48.0);
            if (image == art && size == side)
                return;
            art = image;
            side = size;
            pixels = art == null || side <= 0 ? null : Shrink();
        }

        int[] Shrink()
        {
            using (var small = new Bitmap(side, side, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(art, 0, 0, side, side);
                }
                var data = small.LockBits(new Rectangle(0, 0, side, side), ImageLockMode.ReadOnly, small.PixelFormat);
                var made = new int[side * side];
                Marshal.Copy(data.Scan0, made, 0, made.Length);
                small.UnlockBits(data);
                return made;
            }
        }

        /// <param name="icons">Ícones da barra, já recortados.</param>
        /// <param name="island">Ilha onde o botão fica.</param>
        public void Draw(int[] icons, Size size, Rectangle island, int barHeight, float scale)
        {
            if (pixels == null || button.IsEmpty)
                return;
            int w = size.Width,
                line = Math.Max(1, (int)Math.Round(scale));
            var row = Rectangle.Intersect(
                Rectangle.FromLTRB(island.Left + 2, 9 * line, island.Right - 2, barHeight - 9 * line),
                new Rectangle(Point.Empty, size)
            ); // sem o traço de "aberto" embaixo
            var found = IconMatte.Nearest(icons, w, row, button.Left + button.Width / 2, 5 * line, (int)(26 * scale));
            if (found.IsEmpty)
                return;
            int plate = Math.Max(0, found.Left - 3 * line);
            for (int y = row.Top; y < row.Bottom; y++)
            for (int x = Math.Max(0, found.Left - 1); x < Math.Min(w, found.Right + 1); x++)
                icons[y * w + x] = icons[y * w + plate]; // apaga o original e mantém o realce do botão
            int left = (found.Left + found.Right - side) / 2,
                top = button.Top + (button.Height - side) / 2;
            for (int y = Math.Max(0, top); y < Math.Min(size.Height, top + side); y++)
            for (int x = Math.Max(0, left); x < Math.Min(w, left + side); x++)
                icons[y * w + x] = IconMatte.Over(icons[y * w + x], pixels[(y - top) * side + x - left]);
        }
    }
}
