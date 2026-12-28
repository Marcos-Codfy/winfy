using System;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>
    /// Programas atrás da setinha. A última lista conhecida aparece na hora; a leitura do Windows vem depois
    /// e só avisa a tela se algo mudou.
    /// </summary>
    sealed class HiddenService
    {
        readonly IHiddenIcons device;
        readonly IHiddenMemory memory;
        readonly IRunner run;
        bool reading;

        /// <summary>Nulo até a primeira leitura.</summary>
        public HiddenIcon[] Icons { get; private set; }

        /// <summary>Não há lista para mostrar e a leitura não deu certo.</summary>
        public bool Failed { get; private set; }
        public event Action Changed = delegate { };

        /// <summary>A leitura terminou, com ou sem mudança.</summary>
        public event Action Settled = delegate { };

        public HiddenService(IHiddenIcons icons, IHiddenMemory kept, IRunner runner)
        {
            device = icons;
            memory = kept;
            run = runner;
            run.Work("lembrar ocultos", () =>
            {
                var list = memory.Load();
                run.Screen(() =>
                {
                    if (Icons == null && list != null)
                    {
                        Icons = list;
                        Changed();
                    }
                });
            });
        }

        public void Refresh()
        {
            if (reading)
                return;
            reading = true;
            run.Work("ler ocultos", () =>
            {
                HiddenIcon[] list = null;
                try
                {
                    list = device.Read();
                }
                finally
                {
                    run.Screen(() => Take(list));
                }
            });
        }

        void Take(HiddenIcon[] list)
        {
            reading = false;
            bool failed = list == null && Icons == null,
                news = failed != Failed || list != null && !Same(list, Icons);
            Failed = failed;
            if (list != null && news)
            {
                Icons = list;
                run.Work("guardar ocultos", () => memory.Save(list));
            }
            if (news)
                Changed();
            Settled();
        }

        static bool Same(HiddenIcon[] a, HiddenIcon[] b)
        {
            return b != null && a.Length == b.Length && a.Zip(b, (x, y) => x.Same(y)).All(s => s);
        }

        /// <summary>Antes de abrir o painel: o programa em uso agora é o que recebe o foco no fim.</summary>
        public void Mark()
        {
            device.Mark();
        }

        /// <summary>A lista do Windows ainda está com o foco que pegou emprestado para ser lida.</summary>
        public bool HasFocus
        {
            get { return device.HasFocus; }
        }

        public void Press(HiddenIcon icon, bool menu)
        {
            run.Work("acionar oculto", () => device.Press(icon, menu));
        }
    }
}
