using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Bar.Domain;
using Winfy.Bar.Infrastructure;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Bar.Presentation
{
    /// <summary>
    /// Camada por cima da barra de tarefas, que só desenha: os cliques continuam indo para a barra. Repinta os ícones com a cor
    /// cheia e, no material de vidro, desenha também o fundo, igual ao da bandeja.
    /// </summary>
    sealed class AppsWindow : GlassWindow
    {
        const int Fresh = 0x8000 + 78;
        readonly BarCamera camera;
        readonly bool glass;
        readonly IntPtr Owner;
        Rectangle bar;
        Rectangle[] islands = new Rectangle[0];
        int[] icons,
            behind;
        Rectangle behindArea;
        Size iconSize;
        Bitmap art;
        int[] artPixels;
        int artSide;
        Rectangle button;
        string backdrop = "";
        bool pointer,
            held;
        Point last;
        int lookedAt;
        int sampleAt;
        string laid = "";

        /// <param name="glass">Falso: só os ícones, sobre a barra como ela está.</param>
        public AppsWindow(IntPtr owner, PaintKit kit, bool glass, Action<Exception> failed)
            : base("Winfy Apps", false, kit, () => Environment.TickCount, () => { }, true, owner)
        {
            this.glass = glass;
            Owner = owner;
            IntPtr me = Handle;
            camera = new BarCamera(owner, () => PostMessage(me, Fresh, IntPtr.Zero, IntPtr.Zero), failed);
        }

        /// <summary>O vidro já cobre a barra: o recorte e a borda dela podem seguir a forma dele.</summary>
        public bool Covers
        {
            get { return glass && Visible && Sheet != null; }
        }

        /// <summary>O ponteiro está sobre os ícones: vale desenhar no ritmo da tela.</summary>
        public bool Lively
        {
            get { return Visible && pointer; }
        }

        public void Awake(int ms)
        {
            camera.Aim(Area(), ms);
        }

        /// <summary>Confere se algo mudou atrás da barra e, só nesse caso, lê o fundo de novo.</summary>
        public void BackgroundChanged()
        {
            if (!glass || bar.IsEmpty)
                return;
            string now = Backdrop.Of(bar, Owner);
            if (now != backdrop)
            {
                backdrop = now;
                sampleAt = Clock() + 450;
            }
        }

        /// <summary>Ícone do tema no lugar do original do botão Iniciar. O desenho segue a posição real do botão na imagem da barra.</summary>
        /// <param name="place">Onde o botão deve estar, em coordenadas da barra.</param>
        public void SetStart(Bitmap image, Rectangle place)
        {
            button = place;
            int side = (int)Math.Round(place.Height * 38 / 48.0);
            if (image == art && side == artSide)
                return;
            art = image;
            artSide = side;
            artPixels = null;
            if (art == null || side <= 0)
                return;
            using (var small = new Bitmap(side, side, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    g.DrawImage(art, 0, 0, side, side);
                }
                var data = small.LockBits(
                    new Rectangle(0, 0, side, side),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly,
                    small.PixelFormat
                );
                var pixels = new int[side * side];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                small.UnlockBits(data);
                artPixels = pixels;
            }
        }

        void DressStart()
        {
            if (artPixels == null || button.IsEmpty)
                return;
            int w = iconSize.Width,
                line = Math.Max(1, (int)Math.Round(K));
            var row = Rectangle.Intersect(
                Rectangle.FromLTRB(Area().Left, 9 * line, Area().Right, bar.Height - 9 * line),
                new Rectangle(Point.Empty, iconSize)
            ); // sem o traço de "aberto" embaixo
            var found = IconMatte.Nearest(icons, w, row, button.Left + button.Width / 2, 5 * line, (int)(26 * K));
            if (found.IsEmpty)
                return;
            int plate = Math.Max(0, found.Left - 3 * line);
            for (int y = row.Top; y < row.Bottom; y++)
            for (int x = Math.Max(0, found.Left - 1); x < Math.Min(w, found.Right + 1); x++)
                icons[y * w + x] = icons[y * w + plate]; // apaga o original e mantém o realce do botão
            int left = (found.Left + found.Right - artSide) / 2,
                top = button.Top + (button.Height - artSide) / 2;
            for (int y = Math.Max(0, top); y < Math.Min(iconSize.Height, top + artSide); y++)
            for (int x = Math.Max(0, left); x < Math.Min(w, left + artSide); x++)
                icons[y * w + x] = IconMatte.Over(icons[y * w + x], artPixels[(y - top) * artSide + x - left]);
        }

        Rectangle Area()
        {
            return islands.Length == 0 ? Rectangle.Empty : Rectangle.Inflate(islands.Aggregate(Rectangle.Union), -2, -2);
        }

        /// <summary>Acompanha a barra. As ilhas vêm em coordenadas dela.</summary>
        public void Place(Rectangle barArea, Rectangle[] areas, bool visible, bool moving)
        {
            int now = Clock();
            if (!visible || areas.Length == 0)
            {
                if (Visible)
                    Hide();
                return;
            }
            bool first = bar != barArea;
            bar = barArea;
            K = bar.Height / 48f;
            Em = 12 * K;
            if (first || !areas.SequenceEqual(islands))
            {
                islands = areas;
                Lay();
            }
            camera.Aim(Area(), moving ? 500 : 0);
            if (first || sampleAt != 0 && now - sampleAt >= 0)
            {
                sampleAt = 0;
                if (glass)
                    camera.Sample(Rectangle.Inflate(bar, 0, Edge), Visible ? Handle : IntPtr.Zero);
            }
            Follow();
            if (!Visible && icons != null && (!glass || Sheet != null))
            {
                Wake();
                Render(now);
                Show();
            }
            Frame();
        }

        // A janela só recebe desenho, então quem conta onde está o ponteiro é o Windows.
        void Follow()
        {
            Point p;
            if (!GetCursorPos(out p))
                return;
            bool inside = islands.Any(r => r.Contains(p.X - bar.X, p.Y - bar.Y));
            bool pressed = inside && GetAsyncKeyState(1) < 0;
            if (inside && (p != last || pressed != held))
            {
                bool other = !pointer || pressed != held || Math.Abs(p.X - lookedAt) > 16 * K; // andou o bastante para estar em outro botão
                if (other)
                    lookedAt = p.X;
                camera.Expect(600, other);
                OnMove(new Point(p.X - Bounds.X, p.Y - Bounds.Y));
            }
            held = pressed;
            if (pointer && !inside)
            {
                camera.Expect(500, true);
                OnLeave();
            }
            last = p;
            pointer = inside;
        }

        void Lay()
        {
            var all = islands.Aggregate(Rectangle.Union);
            string now = bar + ";" + string.Join(";", islands);
            if (now == laid)
                return;
            laid = now;
            SetBounds(new Rectangle(bar.X + all.X - Edge, bar.Y + all.Y - Edge, all.Width + 2 * Edge, all.Height + 2 * Edge));
            Melt();
        }

        // Refaz o vidro com o pedaço do fundo que fica atrás das ilhas.
        void Melt()
        {
            if (!glass || behind == null || islands.Length == 0)
                return;
            var under = new int[Bounds.Width * Bounds.Height];
            int dx = Bounds.X - behindArea.X,
                dy = Bounds.Y - behindArea.Y;
            for (int y = 0; y < Bounds.Height; y++)
            {
                int row = Math.Max(0, Math.Min(behindArea.Height - 1, y + dy)) * behindArea.Width,
                    from = Math.Max(0, -dx),
                    to = Math.Min(Bounds.Width, behindArea.Width - dx);
                if (to > from)
                    Array.Copy(behind, row + from + dx, under, y * Bounds.Width + from, to - from);
            }
            var valid = Rectangle.Intersect(Bounds, behindArea);
            valid.Intersect(Screen.FromRectangle(bar).Bounds);
            valid.Offset(-Bounds.X, -Bounds.Y);
            Sheet = new GlassSheet(
                under,
                Bounds.Size,
                valid,
                islands
                    .Select(r =>
                    {
                        r.Offset(bar.X - Bounds.X, bar.Y - Bounds.Y);
                        return r;
                    })
                    .ToArray(),
                islands[0].Height / 2.0,
                Kit.Look,
                K,
                0
            );
            Wake();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg != Fresh)
            {
                base.WndProc(ref m);
                return;
            }
            Rectangle area;
            var fresh = camera.TakeBehind(out area);
            if (fresh != null && (behind == null || area != behindArea || !fresh.SequenceEqual(behind)))
            {
                behind = fresh;
                behindArea = area;
                Melt();
            }
            if (camera.Take(ref icons, out iconSize))
            {
                DressStart();
                Wake();
            }
            if (Visible)
                Frame();
        }

        protected override void Render(int now)
        {
            if (glass && Sheet == null)
                return;
            int w = Bounds.Width,
                h = Bounds.Height;
            if (canvas == null || canvas.Length != w * h)
                canvas = new int[w * h];
            if (glass)
            {
                DrawAll(Bits, Surface, now);
                Marshal.Copy(Bits, canvas, 0, canvas.Length);
            }
            else
                Array.Clear(canvas, 0, canvas.Length);
            bool whole = islands.Length == 1 && islands[0].Width >= bar.Width;
            if (icons != null)
                foreach (var r in islands)
                    for (int y = r.Top; y < Math.Min(r.Bottom, iconSize.Height); y++)
                    {
                        int curve = whole ? 0 : GlassLens.PillIndent(r.Height, y - r.Top) + 2; // fora da curva a captura vem preta
                        for (
                            int x = Math.Max(0, r.Left + curve),
                                i = y * iconSize.Width + x,
                                o = (y + bar.Y - Bounds.Y) * w + x + bar.X - Bounds.X;
                            x < Math.Min(r.Right - curve, iconSize.Width);
                            x++, i++, o++
                        )
                            if (icons[i] != 0)
                                canvas[o] = IconMatte.Over(canvas[o], icons[i]);
                    }
            Marshal.Copy(canvas, 0, Bits, canvas.Length);
            Push(255);
        }

        int[] canvas;

        public override void Dispose()
        {
            camera.Dispose();
            base.Dispose();
        }

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Point p);

        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr window, int message, IntPtr a, IntPtr b);
    }
}
