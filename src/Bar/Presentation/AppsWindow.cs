using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Bar.Application;
using Winfy.Bar.Domain;
using Winfy.Desktop.Application;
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
        readonly IBarCamera camera;
        readonly IBackdrop scenery;
        readonly IPointer mouse;
        readonly StartSwap start = new StartSwap();
        readonly bool glass;
        readonly IntPtr owner;
        Rectangle bar;
        Rectangle[] islands = new Rectangle[0];
        int[] icons,
            behind;
        Rectangle behindArea;
        Size iconSize;
        string backdrop = "";
        bool pointer,
            held;
        Point last;
        int lookedAt;
        int sampleAt;
        string laid = "";

        /// <param name="glass">Falso: só os ícones, sobre a barra como ela está.</param>
        /// <param name="open">Cria a câmera da barra; ela chama a ação recebida, fora da tela, quando há imagem nova.</param>
        public AppsWindow(IntPtr owner, PaintKit kit, bool glass, IBackdrop scenery, IPointer mouse, Func<Action, IBarCamera> open)
            : base("Winfy Apps", false, kit, () => Environment.TickCount, () => { }, true, owner)
        {
            this.glass = glass;
            this.owner = owner;
            this.scenery = scenery;
            this.mouse = mouse;
            IntPtr me = Handle;
            camera = open(() => PostMessage(me, Fresh, IntPtr.Zero, IntPtr.Zero));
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

        /// <summary>Precisa de atenção logo: o ponteiro está na barra, ou há fundo para reler.</summary>
        public bool Busy
        {
            get
            {
                var at = mouse.At;
                return pointer || sampleAt != 0 || at != null && bar.Contains(at.Value);
            }
        }

        /// <summary>Confere se algo mudou atrás da barra e, só nesse caso, lê o fundo de novo.</summary>
        public void BackgroundChanged()
        {
            if (!glass || bar.IsEmpty)
                return;
            string now = scenery.Of(bar, owner);
            if (now != backdrop)
            {
                backdrop = now;
                sampleAt = Clock() + 450;
            }
        }

        /// <summary>Ícone do tema no lugar do original do botão Iniciar.</summary>
        /// <param name="place">Onde o botão deve estar, em coordenadas da barra.</param>
        public void SetStart(Bitmap image, Rectangle place)
        {
            start.Set(image, place);
        }

        // Sem a beirada, que o recorte da barra pode deixar preta.
        Rectangle[] Icons()
        {
            return islands.Select(r => Rectangle.Inflate(r, -2, -2)).ToArray();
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
            camera.Aim(Icons(), moving ? 500 : 0);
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
            var at = mouse.At;
            if (at == null)
                return;
            var p = at.Value;
            bool inside = islands.Any(r => r.Contains(p.X - bar.X, p.Y - bar.Y));
            bool pressed = inside && mouse.LeftDown;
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
            var valid = Rectangle.Intersect(Bounds, behindArea);
            valid.Intersect(Screen.FromRectangle(bar).Bounds);
            valid.Offset(-Bounds.X, -Bounds.Y);
            var panes = islands.Select(r => new Rectangle(r.X + bar.X - Bounds.X, r.Y + bar.Y - Bounds.Y, r.Width, r.Height)).ToArray();
            Sheet = new GlassSheet(Behind(), Bounds.Size, valid, panes, islands[0].Height / 2.0, Kit.Look, K, 0);
            Wake();
        }

        int[] Behind()
        {
            var under = new int[Bounds.Width * Bounds.Height];
            int dx = Bounds.X - behindArea.X,
                dy = Bounds.Y - behindArea.Y,
                from = Math.Max(0, -dx),
                to = Math.Min(Bounds.Width, behindArea.Width - dx);
            for (int y = 0; y < Bounds.Height && to > from; y++)
            {
                int row = Math.Max(0, Math.Min(behindArea.Height - 1, y + dy)) * behindArea.Width;
                Array.Copy(behind, row + from + dx, under, y * Bounds.Width + from, to - from);
            }
            return under;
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
                start.Draw(icons, iconSize, islands[0], bar.Height, K);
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
        static extern bool PostMessage(IntPtr window, int message, IntPtr a, IntPtr b);
    }
}
