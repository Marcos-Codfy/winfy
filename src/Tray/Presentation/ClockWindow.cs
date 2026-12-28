using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Ilha do relógio nas barras dos outros monitores, onde o Windows só mostra a hora e a data.</summary>
    sealed class ClockWindow : IslandWindow
    {
        public readonly Segment ClockItem;

        public ClockWindow(PaintKit kit, GlassMaker glass, Func<int> now, Action wake, Func<TrayState> state)
            : base("Winfy Relógio", kit, glass, now, wake, state)
        {
            ClockItem = ClockPart(Side.Center);
        }

        protected override float[] Widths(Painter probe)
        {
            return new[] { ClockWidth(probe) };
        }
    }
}
