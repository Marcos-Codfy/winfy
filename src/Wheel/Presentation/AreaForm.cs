using System;
using System.Drawing;
using System.Windows.Forms;
using Winfy.Desktop.Application;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Marcar um retângulo.</summary>
    sealed class AreaForm : PickForm
    {
        readonly Action<Bitmap> done;
        Point from;
        bool dragging;

        public AreaForm(IScreenPhoto photo, Action<Bitmap> done)
            : base(photo)
        {
            this.done = done;
        }

        Rectangle Area
        {
            get
            {
                return Rectangle.FromLTRB(Math.Min(from.X, At.X), Math.Min(from.Y, At.Y), Math.Max(from.X, At.X), Math.Max(from.Y, At.Y));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                from = At = e.Location;
                dragging = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging)
                return;
            var old = Area;
            At = e.Location;
            var all = Rectangle.Union(old, Area);
            all.Inflate(4, 4);
            Invalidate(all);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging)
                return;
            dragging = false;
            At = e.Location;
            var area = Rectangle.Intersect(Area, new Rectangle(Point.Empty, Shot.Size));
            if (area.Width < 6 || area.Height < 6)
            {
                Invalidate();
                return;
            } // clique sem arrastar: espera a pessoa marcar
            var cut = Shot.Clone(area, Shot.PixelFormat);
            Close();
            done(cut);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.DrawImage(Shot, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            using (var dim = new SolidBrush(System.Drawing.Color.FromArgb(120, 0, 0, 0)))
            using (var rest = new Region(ClientRectangle))
            {
                if (dragging)
                    rest.Exclude(Area);
                e.Graphics.FillRegion(dim, rest);
            }
            if (dragging)
                using (var pen = new Pen(System.Drawing.Color.White, 2))
                    e.Graphics.DrawRectangle(pen, Area);
            else
            {
                var s = Screen.FromPoint(Cursor.Position).Bounds;
                Label(
                    e.Graphics,
                    "Arraste sobre o texto. Esc cancela.",
                    new Point(s.X - Left + s.Width / 2 - 135, s.Y - Top + 40),
                    ClientRectangle
                );
            }
        }
    }
}
