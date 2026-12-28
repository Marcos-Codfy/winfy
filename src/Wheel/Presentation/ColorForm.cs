using System;
using System.Drawing;
using System.Windows.Forms;
using Winfy.Desktop.Application;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Escolher um ponto, com uma lente que mostra os vizinhos dele.</summary>
    sealed class ColorForm : PickForm
    {
        const int Cells = 11,
            Cell = 13;
        readonly Action<Color> done;

        public ColorForm(IScreenPhoto photo, Action<Color> done)
            : base(photo)
        {
            this.done = done;
            Cursor = Cursors.Cross;
        }

        Rectangle Lens
        {
            get
            {
                var s = Screen.FromPoint(new Point(At.X + Left, At.Y + Top)).Bounds;
                s.Offset(-Left, -Top);
                int w = Cells * Cell,
                    h = w + 40;
                return new Rectangle(
                    At.X + 24 + w > s.Right ? At.X - 24 - w : At.X + 24,
                    At.Y + 24 + h > s.Bottom ? At.Y - 24 - h : At.Y + 24,
                    w,
                    h
                );
            }
        }
        Color Now
        {
            get { return Shot.GetPixel(Math.Max(0, Math.Min(Shot.Width - 1, At.X)), Math.Max(0, Math.Min(Shot.Height - 1, At.Y))); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Move(e.Location);
        }

        new void Move(Point to)
        {
            var old = Lens;
            At = to;
            var all = Lens;
            old.Inflate(6, 6);
            all.Inflate(6, 6);
            Invalidate(old);
            Invalidate(all);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            At = e.Location;
            var c = Now;
            Close();
            done(c);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (IsDisposed)
                return;
            int dx = e.KeyCode == Keys.Left ? -1
                : e.KeyCode == Keys.Right ? 1
                : 0,
                dy = e.KeyCode == Keys.Up ? -1
                : e.KeyCode == Keys.Down ? 1
                : 0;
            if (dx != 0 || dy != 0)
                Cursor.Position = new Point(Cursor.Position.X + dx, Cursor.Position.Y + dy); // um ponto por vez
            else if (e.KeyCode == Keys.Enter)
            {
                var c = Now;
                Close();
                done(c);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.DrawImage(Shot, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            var box = Lens;
            var c = Now;
            int half = Cells / 2;
            for (int y = 0; y < Cells; y++)
            for (int x = 0; x < Cells; x++)
            {
                int px = At.X + x - half,
                    py = At.Y + y - half;
                bool ok = px >= 0 && py >= 0 && px < Shot.Width && py < Shot.Height;
                using (var b = new SolidBrush(ok ? Shot.GetPixel(px, py) : System.Drawing.Color.Black))
                    g.FillRectangle(b, box.X + x * Cell, box.Y + y * Cell, Cell, Cell);
            }
            g.DrawRectangle(Pens.Black, box.X + half * Cell - 1, box.Y + half * Cell - 1, Cell + 1, Cell + 1);
            g.DrawRectangle(Pens.White, box.X + half * Cell, box.Y + half * Cell, Cell - 1, Cell - 1);
            using (var pen = new Pen(System.Drawing.Color.White, 2))
                g.DrawRectangle(pen, box.X, box.Y, Cells * Cell, Cells * Cell);
            Label(g, "#" + (c.ToArgb() & 0xFFFFFF).ToString("X6"), new Point(box.X, box.Y + Cells * Cell + 6), ClientRectangle);
        }
    }
}
