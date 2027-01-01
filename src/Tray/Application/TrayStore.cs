using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Guarda o que a bandeja mostra. Um ajuste da pessoa vale na hora, e leituras feitas antes dele não puxam o valor de volta.</summary>
    sealed class TrayStore
    {
        readonly IRunner run;
        int heldUntil;
        bool known;

        public TrayState State { get; private set; }
        public event Action Changed = delegate { };
        public event Action<string, bool> Told = delegate { };
        public event Action<string> Refused = delegate { };

        public TrayStore(IRunner runner)
        {
            run = runner;
            State = new TrayState();
            heldUntil = run.Now;
        }

        /// <summary>Lê fora da tela e aplica nela, se a pessoa não mexeu em nada nesse meio tempo.</summary>
        public void Read(string key, Func<Action<TrayState>> reading)
        {
            run.Work("ler " + key, () =>
            {
                int began = run.Now;
                var patch = reading();
                run.Screen(() =>
                {
                    if (began - heldUntil >= 0)
                        Take(patch);
                });
            });
        }

        /// <summary>Mostra uma leitura e avisa o que mudou.</summary>
        void Take(Action<TrayState> patch)
        {
            TrayState old = State,
                s = old.Copy();
            patch(s);
            State = s;
            bool first = !known;
            known = s.Volume >= 0 || s.Battery >= 0 || s.WifiOn;
            if (!first)
                foreach (var news in TrayNews.Between(old, s))
                    Told(news.Key, news.Value);
            if (first || !s.Same(old))
                Changed();
        }

        /// <param name="hold">Por quanto tempo ignorar leituras.</param>
        public void Change(Action<TrayState> patch, int hold)
        {
            heldUntil = run.Now + hold;
            Show(patch);
        }

        /// <summary>Muda o que está na tela sem segurar as leituras dos outros aparelhos.</summary>
        public void Show(Action<TrayState> patch)
        {
            TrayState old = State,
                s = old.Copy();
            patch(s);
            State = s;
            if (!s.Same(old))
                Changed();
        }

        public void Tell(string icon, bool on)
        {
            Told(icon, on);
        }

        /// <summary>O computador recusou o ajuste: as próximas leituras voltam a valer.</summary>
        public void Refuse(string icon)
        {
            heldUntil = run.Now;
            Refused(icon);
        }
    }
}
