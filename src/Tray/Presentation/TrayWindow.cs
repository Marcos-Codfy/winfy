using System;
using System.Drawing;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>A ilha da bandeja: seta, idioma, rede com som e bateria, e o relógio.</summary>
    sealed class TrayWindow : IslandWindow
    {
        readonly Action<int> scroll;
        public readonly Segment Hidden,
            Language,
            Status,
            ClockItem;

        /// <param name="scroll">Roda do mouse sobre a rede, o som e a bateria: ajusta o volume.</param>
        public TrayWindow(PaintKit kit, GlassMaker glass, Func<int> now, Action wake, Func<TrayState> state, Action<int> scroll)
            : base("Winfy Bandeja", kit, glass, now, wake, state)
        {
            this.scroll = scroll;
            Hidden = Part("Ícones ocultos", new[] { "chevron" }, DrawArrow);
            Language = Part("Idioma do teclado", new[] { "language" }, (s, p, t) =>
            {
                var l = Lines(s.Box);
                s.Rolling(p, State().Language, l[0], Side.Center, t);
                p.Text(State().Layout, l[1], .94f, false, Side.Center, 1);
            });
            Status = Part("Rede, som e bateria", new[] { "wifi", "phone", "screen", "sound", "battery" }, DrawStatus);
            ClockItem = ClockPart(Side.Right);
        }

        void DrawArrow(Segment s, Painter p, int now)
        {
            float side = 1.4f * Em,
                x = s.Box.Left + s.Box.Width / 2,
                y = s.Box.Top + s.Box.Height / 2;
            var saved = p.G.Save();
            p.G.TranslateTransform(x, y);
            p.G.RotateTransform((float)s.Turn.At(now));
            p.G.TranslateTransform(-x, -y);
            s.IconAt(p, "chevron", new RectangleF(x - side / 2, y - side / 2, side, side), now);
            p.G.Restore(saved);
        }

        void DrawStatus(Segment s, Painter p, int now)
        {
            float e = Em,
                i = 1.4f * e,
                y = s.Box.Top + (s.Box.Height - i) / 2,
                x = s.Box.Left + .7f * e;
            s.IconAt(p, NetLinks.Icon(State().Link), new RectangleF(x, y, i, i), now);
            x += i + .85f * e;
            s.IconAt(p, "sound", new RectangleF(x, y, i, i), now);
            x += i + .85f * e;
            if (State().Battery < 0)
                return;
            s.IconAt(p, "battery", new RectangleF(x, y, 1.75f * e, i), now);
            x += 1.75f * e + .4f * e;
            p.Text(State().Battery + "%", new RectangleF(x, s.Box.Top, s.Box.Right - x, s.Box.Height), 1, true, Side.Left, 1);
        }

        protected override float[] Widths(Painter probe)
        {
            var s = State();
            float e = Em,
                word = Math.Max(probe.Measure(s.Language, 1, true), probe.Measure(s.Layout, .94f, false)),
                percent = s.Battery < 0 ? 0 : probe.Measure("100%", 1, true);
            Language.Enabled = s.Language != "";
            return new[]
            {
                2.6f * e,
                Language.Enabled ? word + 1.4f * e : 0,
                1.4f * e * 3 + .85f * e + (percent > 0 ? .85f * e + 1.75f * e + .4f * e + percent : 0),
                ClockWidth(probe),
            };
        }

        protected override void OnWheel(Point at, int steps)
        {
            if (Status.Contains(at))
                scroll(steps);
            else
                base.OnWheel(at, steps);
        }
    }
}
