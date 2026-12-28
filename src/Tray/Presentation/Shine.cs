using System;
using System.Drawing;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Luz do vidro que segue o ponteiro: um brilho sob ele e o filete da borda virado para o mesmo lado.</summary>
    sealed class Shine
    {
        Glide glow = new Glide(0),
            turn = new Glide(-.125);
        PointF at;

        public void Follow(Point pointer, Size window, bool rim, int now)
        {
            at = pointer;
            glow.Go(1, now, Widget.Still ? 0 : 220, Ease.Out);
            if (!rim || Widget.Still)
                return;
            // Pelo caminho mais curto até o lado do ponteiro.
            double want = Math.Atan2(pointer.Y - window.Height / 2.0, pointer.X - window.Width / 2.0) / (2 * Math.PI) + .25;
            want += Math.Round(turn.Target - want);
            turn.Go(want, now, 260, Ease.Out);
        }

        public void Fade(int now)
        {
            glow.Go(0, now, Widget.Still ? 0 : 300, Ease.Out);
        }

        public bool Moving(int now)
        {
            return glow.Moving(now) | turn.Moving(now);
        }

        public void Compose(GlassSheet sheet, IntPtr bits, int now)
        {
            sheet.Compose(bits, at, glow.At(now), turn.At(now));
        }
    }
}
