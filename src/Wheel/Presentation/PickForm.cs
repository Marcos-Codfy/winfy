using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Winfy.Desktop.Application;
using Winfy.Tray.Presentation;

namespace Winfy.Wheel.Presentation
{
    /// <summary>A imagem da tela, parada, cobrindo todos os monitores. Esc ou botão direito desiste.</summary>
    abstract class PickForm : Form
    {
        protected readonly Bitmap Shot;
        protected Point At;

        protected PickForm(IScreenPhoto photo)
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
                ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque,
                true
            );
            Shot = photo.Take(all);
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
}
