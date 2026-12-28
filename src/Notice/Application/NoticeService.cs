using System;
using Winfy.Tray.Application;

namespace Winfy.Notice.Application
{
    /// <summary>
    /// Decide quando mostrar o aviso de volume ou brilho. Só aparece quando o do Windows apareceria:
    /// ao apertar as teclas, e não ao mexer no controle do painel.
    /// </summary>
    sealed class NoticeService
    {
        const int Near = 450,
            Wait = 160;
        readonly IVolume volume;
        readonly IBrightness brightness;
        readonly INativeNotice native;
        readonly IVolumeKeys keys;
        readonly IRunner run;
        int soundAt,
            lightAt,
            shownAt;
        bool pending;

        public double Volume { get; private set; }
        public double Brightness { get; private set; }
        public bool Muted { get; private set; }

        /// <summary>Mostrar o aviso. Verdadeiro: o valor já estava no limite e não mudou.</summary>
        public event Action<NoticeKind, bool> Show = delegate { };
        public event Action Changed = delegate { };

        public NoticeService(
            IVolume volume,
            IBrightness brightness,
            IBrightnessEvents lights,
            INativeNotice native,
            IVolumeKeys keys,
            IRunner runner
        )
        {
            this.volume = volume;
            this.brightness = brightness;
            this.native = native;
            this.keys = keys;
            run = runner;
            Volume = Brightness = -1;
            soundAt = lightAt = run.Now - 10000;
            volume.Changed += () =>
            {
                bool key = keys.Pressed;
                run.Work("aviso som", () =>
                {
                    double v = volume.Level;
                    bool m = volume.Muted;
                    run.Screen(() => TakeSound(v, m, key));
                });
            };
            lights.Changed += v =>
                run.Screen(() =>
                {
                    Brightness = v;
                    lightAt = run.Now;
                    Arrive(NoticeKind.Brightness);
                });
            native.Shown += OnNative;
            run.Work("aviso inicio", () =>
            {
                double v = volume.Level,
                    b = brightness.Level;
                bool m = volume.Muted;
                run.Screen(() =>
                {
                    Volume = v;
                    Muted = m;
                    Brightness = b;
                });
            });
        }

        void TakeSound(double level, bool muted, bool key)
        {
            Volume = level;
            Muted = muted;
            soundAt = run.Now;
            if (key)
            {
                pending = false;
                Show(NoticeKind.Volume, false);
            }
            else
                Arrive(NoticeKind.Volume);
        }

        // O valor chegou: vale se o aviso do Windows está na tela ou acabou de ser pedido.
        void Arrive(NoticeKind kind)
        {
            if (pending || native.Visible)
            {
                pending = false;
                Show(kind, false);
            }
            else
                Changed();
        }

        void OnNative()
        {
            shownAt = run.Now;
            if (run.Now - soundAt < Near)
                Show(NoticeKind.Volume, false);
            else if (run.Now - lightAt < Near)
                Show(NoticeKind.Brightness, false);
            else
            {
                pending = true;
                Recheck();
            }
        }

        // Se o aviso da mudança se perdeu, por exemplo em uma troca de saída de som, o valor lido agora mostra que era o volume.
        void Recheck()
        {
            run.Work("aviso conferir", () =>
            {
                double v = volume.Level;
                bool m = volume.Muted;
                run.Screen(() =>
                {
                    if (v >= 0 && (m != Muted || Math.Abs(v - Volume) > .001))
                        TakeSound(v, m, false);
                });
            });
        }

        /// <summary>Há um aviso do Windows sem explicação ainda.</summary>
        public bool Pending
        {
            get { return pending; }
        }

        /// <summary>Nada mudou: ou o valor está no limite, ou o aviso é de outro assunto e continua sendo o do Windows.</summary>
        public void Tick()
        {
            if (!pending || run.Now - shownAt < Wait)
                return;
            pending = false;
            var kind = native.Kind;
            if (kind == NoticeKind.Volume && (Volume <= 0 || Volume >= 1))
                Show(kind, true);
            else if (kind == NoticeKind.Brightness && (Brightness <= 0 || Brightness >= 1))
                Show(kind, true);
            else
                native.Cover(false);
        }

        public void SetVolume(double v)
        {
            Volume = Clamp(v);
            if (v > 0)
                Muted = false;
            double level = Volume;
            Changed();
            run.Work("aviso volume", () =>
            {
                volume.Level = level;
                if (level > 0)
                    volume.Muted = false;
            });
        }

        public void SetBrightness(double v)
        {
            double level = Brightness = Clamp(v);
            Changed();
            run.Work("aviso brilho", () => brightness.Level = level);
        }

        public void ToggleMute()
        {
            bool m = Muted = !Muted;
            Changed();
            run.Work("aviso mudo", () => volume.Muted = m);
        }

        static double Clamp(double v)
        {
            return Math.Max(0, Math.Min(1, v));
        }
    }
}
