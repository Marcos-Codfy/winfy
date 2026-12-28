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
            Wait = 160,
            Every = 1000,
            Tries = 15;
        readonly IVolume volume;
        readonly IBrightness brightness;
        readonly INativeNotice native;
        readonly IVolumeKeys keys;
        readonly IRunner run;
        int soundAt,
            lightAt,
            shownAt,
            retryAt,
            retries;
        bool pending,
            silent; // a última leitura não achou saída de som
        volatile bool keyed; // uma tecla de volume foi apertada e o valor dela ainda não chegou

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
                if (keys.Pressed)
                    keyed = true; // guardado à parte: um segundo aviso toma o lugar do primeiro na fila
                ReadSound();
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
                    if (v < 0)
                        Lost();
                });
            });
        }

        void ReadSound()
        {
            run.Work("aviso som", () =>
            {
                double v = volume.Level;
                bool m = volume.Muted;
                run.Screen(() => TakeSound(v, m));
            });
        }

        void TakeSound(double level, bool muted)
        {
            bool key = keyed;
            keyed = false;
            if (level < 0)
            {
                Lost();
                return;
            }
            silent = false;
            bool same = muted == Muted && Math.Abs(level - Volume) <= .001;
            Volume = level;
            Muted = muted;
            if (!same || key)
                soundAt = run.Now;
            if (key)
            {
                pending = false;
                Show(NoticeKind.Volume, false);
            }
            else if (same)
                Changed();
            else
                Arrive(NoticeKind.Volume);
        }

        // Um fone que acabou de conectar pode levar alguns segundos para responder.
        void Lost()
        {
            if (!silent)
                retries = Tries;
            silent = true;
            retryAt = run.Now + Every;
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
                if (keys.Pressed)
                    keyed = true;
                ReadSound(); // se o aviso da mudança se perdeu, o valor lido agora mostra que era o volume
            }
        }

        /// <summary>Há um aviso do Windows sem explicação ainda.</summary>
        public bool Pending
        {
            get { return pending; }
        }

        /// <summary>
        /// Nada mudou até agora: o valor está no limite, ou o aparelho demora a responder. Se o aviso é de volume ou de
        /// brilho, mostra o valor conhecido, e o novo entra quando chegar. Se é de outro assunto, continua sendo o do Windows.
        /// </summary>
        public void Tick()
        {
            if (!pending || run.Now - shownAt < Wait)
                return;
            pending = false;
            var kind = native.Kind;
            double value =
                kind == NoticeKind.Volume && !silent ? Volume
                : kind == NoticeKind.Brightness ? Brightness
                : -1;
            if (value >= 0)
                Show(kind, value <= 0 || value >= 1);
            else
                native.Cover(false);
        }

        /// <summary>Uma vez por segundo: sem resposta da saída de som, tenta de novo por um tempo.</summary>
        public void Second()
        {
            if (!silent || retries == 0 || run.Now - retryAt < 0)
                return;
            retries--;
            ReadSound();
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
