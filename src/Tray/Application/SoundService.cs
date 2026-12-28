using System;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Casos de uso do som: por onde sai e o volume de cada programa.</summary>
    sealed class SoundService
    {
        const int Hold = 900;
        readonly IOutputs outputs;
        readonly IAppSounds apps;
        readonly IRunner run;
        int heldUntil;

        public SoundOutput[] Outputs { get; private set; }
        public AppSound[] Apps { get; private set; }
        public bool Loaded { get; private set; }
        public string Failed { get; private set; }
        public event Action Changed = delegate { };

        public SoundService(IOutputs outputs, IAppSounds apps, IRunner runner)
        {
            this.outputs = outputs;
            this.apps = apps;
            run = runner;
            Outputs = new SoundOutput[0];
            Apps = new AppSound[0];
            Failed = "";
            heldUntil = run.Now;
        }

        public void Start()
        {
            Loaded = false;
            Failed = "";
            Refresh();
        }

        public void Tick()
        {
            Refresh();
        }

        void Refresh()
        {
            run.Work("ler sons", () =>
            {
                int asked = run.Now;
                var o = outputs.Read();
                var a = apps.Read();
                run.Screen(() =>
                {
                    if (asked - heldUntil < 0)
                        return;
                    Outputs = o;
                    Apps = a;
                    Loaded = true;
                    Changed();
                });
            });
        }

        public void Choose(string id)
        {
            foreach (var o in Outputs)
                o.Current = o.Id == id; // a tela muda na hora
            heldUntil = run.Now + Hold;
            Failed = "";
            Changed();
            run.Work("trocar saida", () =>
            {
                if (outputs.Choose(id))
                    return;
                run.Screen(() =>
                {
                    Failed = id;
                    heldUntil = run.Now;
                    Refresh();
                });
            });
        }

        public AppSound App(string id)
        {
            return Apps.FirstOrDefault(a => a.Id == id);
        }

        public void SetLevel(string id, double level)
        {
            Set(id, a =>
            {
                a.Level = Math.Max(0, Math.Min(1, level));
                if (level > 0)
                    a.Muted = false;
            });
        }

        public void ToggleMute(string id)
        {
            Set(id, a => a.Muted = !a.Muted);
        }

        void Set(string id, Action<AppSound> change)
        {
            var a = App(id);
            if (a == null)
                return; // o programa fechou enquanto a lista estava aberta
            change(a);
            heldUntil = run.Now + Hold;
            double level = a.Level;
            bool muted = a.Muted;
            run.Work("volume de " + id, () => apps.Set(id, level, muted));
        }
    }
}
