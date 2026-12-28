using System;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Tamanho e transparência da roleta enquanto ela abre e fecha. Com uma escolha feita, ela cresce um pouco antes de sumir.</summary>
    sealed class WheelMotion
    {
        const int OpenTime = 340,
            CloseTime = 150,
            ChooseTime = 240;
        int opened,
            closing;
        bool chosen;

        public bool Closing { get; private set; }

        public void Open(int now)
        {
            Closing = false;
            opened = now;
        }

        public void Close(bool done, int now)
        {
            Closing = true;
            chosen = done;
            closing = now;
        }

        public void Reset()
        {
            Closing = false;
        }

        public bool Moving(int now)
        {
            return Closing || !Widget.Still && now - opened < OpenTime;
        }

        /// <summary>Terminou de fechar.</summary>
        public bool Ended(int now)
        {
            return Closing && (Widget.Still || now - closing >= (chosen ? ChooseTime : CloseTime));
        }

        public void At(int now, out double size, out double fade)
        {
            size = fade = 1;
            if (Closing)
            {
                double t = (now - closing) / (double)(chosen ? ChooseTime : CloseTime),
                    k = Ease.In.At(t);
                size = chosen && t < .3 ? 1 + .12 * t : 1 - .35 * k;
                fade = 1 - k;
            }
            else if (Moving(now))
            {
                double t = (now - opened) / (double)OpenTime;
                size = Math.Min(1.12, .35 + .65 * Ease.Grow.At(t));
                fade = Math.Min(1, .1 + t * 2.6);
            }
        }
    }
}
