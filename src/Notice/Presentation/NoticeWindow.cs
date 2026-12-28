using System;
using System.Drawing;
using Winfy.Notice.Application;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Notice.Presentation
{
    /// <summary>Pílula de vidro que nasce da barra ao apertar volume ou brilho. Aceita arrastar e a roda do mouse.</summary>
    sealed class NoticeWindow : GlassWindow
    {
        const int GrowTime = 380,
            SinkTime = 220,
            Stay = 1700;
        readonly SliderTile sound,
            light;
        int opened,
            closing = -1,
            lastAt;
        bool over;
        Rectangle box;
        public bool Busy
        {
            get { return Visible; }
        }

        public NoticeWindow(PaintKit kit, Func<int> now, Action wake, NoticeService pc)
            : base("Winfy Aviso", false, kit, now, wake)
        {
            sound = new SliderTile
            {
                Icon = "sound",
                Name = "Som",
                Slim = true,
                Value = () => pc.Volume,
                Set = pc.SetVolume,
                Mute = pc.ToggleMute,
                State = () => new TrayState { Volume = pc.Volume, Muted = pc.Muted },
            };
            light = new SliderTile
            {
                Icon = "sun",
                Name = "Tela",
                Slim = true,
                Value = () => pc.Brightness,
                Set = pc.SetBrightness,
            };
        }

        /// <param name="screen">Tela onde aparecer.</param>
        /// <param name="bottom">Altura do topo da barra de tarefas.</param>
        public void Tell(NoticeKind kind, bool limit, Rectangle screen, int bottom, float scale)
        {
            int now = Clock();
            var tile = kind == NoticeKind.Volume ? sound : light;
            lastAt = now;
            bool fresh = !Visible || closing != -1;
            if (!Visible)
                Open(screen, bottom, scale);
            if (fresh)
            {
                closing = -1;
                opened = now;
            }
            if (Items.Count == 0 || Items[0] != tile)
            {
                tile.Box = box;
                tile.Radius = box.Height / 2f;
                Replace(new Widget[] { tile });
            }
            if (limit)
                tile.Shake(now);
            Wake();
            if (!Visible)
            {
                Render(now);
                Show();
            }
        }

        void Open(Rectangle screen, int bottom, float scale)
        {
            K = scale;
            Em = 15 * K;
            int m = (int)(18 * K),
                w = (int)(17 * Em),
                h = (int)(3.1 * Em);
            var bounds = new Rectangle(screen.Left + (screen.Width - w) / 2 - m, bottom - (int)(12 * K) - h - m, w + 2 * m, h + 2 * m);
            box = new Rectangle(m, m, w, h);
            SetBounds(bounds);
            var valid = Rectangle.Intersect(bounds, screen);
            valid.Offset(-bounds.X, -bounds.Y);
            Sheet = new GlassSheet(
                ScreenSampler.Read(bounds, IntPtr.Zero) ?? new int[bounds.Width * bounds.Height],
                bounds.Size,
                valid,
                new[] { box },
                box.Height / 2.0,
                Kit.Look,
                K,
                0
            );
        }

        /// <summary>Some depois de um tempo sem novidade, a não ser com o ponteiro em cima.</summary>
        public void Tick()
        {
            if (Visible && closing == -1 && !over && Clock() - lastAt > Stay)
            {
                closing = Clock();
                Wake();
            }
        }

        protected override void OnMove(Point at)
        {
            over = true;
            lastAt = Clock();
            base.OnMove(at);
        }

        protected override void OnLeave()
        {
            over = false;
            lastAt = Clock();
            base.OnLeave();
        }

        protected override bool Entering(int now)
        {
            return closing != -1 || !Widget.Still && now - opened < GrowTime;
        }

        public override bool Frame()
        {
            if (closing != -1 && (Widget.Still || Clock() - closing >= SinkTime))
            {
                closing = -1;
                Hide();
                Sheet = null;
                return false;
            }
            return base.Frame();
        }

        protected override void Render(int now)
        {
            if (Sheet == null)
                return;
            double sx = 1,
                sy = 1,
                fade = 1;
            if (closing != -1)
            {
                double t = Ease.In.At((now - closing) / (double)SinkTime);
                sx = 1 - .5 * t;
                sy = 1 - .5 * t;
                fade = 1 - t;
            }
            else if (!Widget.Still)
            {
                double x = (now - opened) / (double)GrowTime,
                    t = Ease.Grow.At(x);
                sx = .3 + .7 * t;
                sy = .55 + .45 * t;
                fade = Math.Min(1, .15 + x * 3);
            }
            DrawStretched(now, new PointF(Bounds.Width / 2f, box.Bottom + 8 * K), sx, sy, fade);
        }
    }
}
