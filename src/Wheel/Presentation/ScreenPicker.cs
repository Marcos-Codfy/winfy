using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Congela a imagem da tela para a pessoa marcar uma área ou escolher um ponto. A imagem só vive enquanto isso.</summary>
    sealed class ScreenPicker : IPicker, IDisposable
    {
        PickForm open;

        public void Area(Action<Bitmap> done)
        {
            Show(new AreaForm(done));
        }

        public void Color(Action<Color> done)
        {
            Show(new ColorForm(done));
        }

        void Show(PickForm f)
        {
            Dispose();
            open = f;
            f.FormClosed += delegate
            {
                if (open == f)
                    open = null;
            };
            f.Show();
            f.Activate();
        }

        public void Dispose()
        {
            if (open != null)
                open.Close();
            open = null;
        }

        abstract class PickForm : Form
        {
            protected readonly Bitmap Shot;
            protected Point At;

            protected PickForm()
            {
                var all = SystemInformation.VirtualScreen;
                Text = "Winfy Seleção";
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                Bounds = all;
                Cursor = Cursors.Cross;
                KeyPreview = true;
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint
                        | ControlStyles.UserPaint
                        | ControlStyles.OptimizedDoubleBuffer
                        | ControlStyles.Opaque,
                    true
                );
                Shot = new Bitmap(all.Width, all.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                using (var g = Graphics.FromImage(Shot))
                    g.CopyFromScreen(all.Location, Point.Empty, all.Size);
                At = new Point(Cursor.Position.X - all.X, Cursor.Position.Y - all.Y);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                    Close();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                    Close();
            }

            protected override void Dispose(bool all)
            {
                if (all)
                    Shot.Dispose();
                base.Dispose(all);
            }

            protected static void Label(Graphics g, string text, Point at, Rectangle area)
            {
                using (var font = new Font("Segoe UI Semibold", 15, GraphicsUnit.Pixel))
                using (var dark = new SolidBrush(System.Drawing.Color.FromArgb(235, 18, 9, 36)))
                {
                    var size = Size.Ceiling(g.MeasureString(text, font));
                    var box = new Rectangle(
                        Math.Min(at.X, area.Right - size.Width - 24),
                        Math.Min(at.Y, area.Bottom - 34),
                        size.Width + 20,
                        32
                    );
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var p = Painter.Round(box, 10))
                        g.FillPath(dark, p);
                    g.DrawString(text, font, Brushes.White, box.X + 10, box.Y + 6);
                    g.SmoothingMode = SmoothingMode.None;
                }
            }
        }

        sealed class AreaForm : PickForm
        {
            readonly Action<Bitmap> done;
            Point from;
            bool dragging;

            public AreaForm(Action<Bitmap> done)
            {
                this.done = done;
            }

            Rectangle Area
            {
                get
                {
                    return Rectangle.FromLTRB(
                        Math.Min(from.X, At.X),
                        Math.Min(from.Y, At.Y),
                        Math.Max(from.X, At.X),
                        Math.Max(from.Y, At.Y)
                    );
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

        sealed class ColorForm : PickForm
        {
            const int Cells = 11,
                Cell = 13;
            readonly Action<Color> done;

            public ColorForm(Action<Color> done)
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
}
