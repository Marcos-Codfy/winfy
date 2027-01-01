using System;
using System.Linq;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Casos de uso dos aparelhos Bluetooth pareados.</summary>
    sealed class GadgetService
    {
        const int Patience = 15000;
        readonly IGadgets gadgets;
        readonly IGadgetPower power;
        readonly IRunner run;
        int began;
        bool wanted;

        public Gadget[] List { get; private set; }
        public bool Loaded { get; private set; }
        public string Busy { get; private set; }
        public string Failed { get; private set; }
        public event Action Changed = delegate { };

        public GadgetService(IGadgets gadgets, IGadgetPower power, IRunner runner)
        {
            this.gadgets = gadgets;
            this.power = power;
            run = runner;
            List = new Gadget[0];
            Busy = Failed = "";
        }

        public void Start()
        {
            Loaded = false;
            Failed = "";
            Refresh();
        }

        /// <summary>Uma vez por segundo, com a lista aberta.</summary>
        public void Tick()
        {
            if (Busy != "" && run.Now - began > Patience)
            {
                Failed = Busy;
                Busy = "";
                Changed();
            }
            Refresh();
        }

        void Refresh()
        {
            run.Work("ler aparelhos", () =>
            {
                var list = gadgets.Read();
                var charges = power.Read();
                foreach (var g in list.Where(g => g.Connected)) // desligado, o Windows ainda guarda a última carga
                    g.Battery = charges.Where(c => c.Container == g.Container).Select(c => c.Battery).DefaultIfEmpty(-1).Max();
                run.Screen(() => Take(list));
            });
        }

        void Take(Gadget[] list)
        {
            var order = List.Select(g => g.Id).ToList();
            List = list.OrderBy(g =>
                {
                    int i = order.IndexOf(g.Id);
                    return i < 0 ? int.MaxValue : i;
                })
                .ToArray();
            Loaded = true;
            var target = List.FirstOrDefault(g => g.Id == Busy);
            if (target != null && target.Connected == wanted)
                Busy = "";
            Changed();
        }

        /// <summary>Conecta ou desconecta um fone ou caixa de som.</summary>
        public void Toggle(Gadget gadget)
        {
            if (Busy != "" || !gadget.CanConnect)
                return;
            Busy = gadget.Id;
            Failed = "";
            wanted = !gadget.Connected;
            began = run.Now;
            Changed();
            run.Work("conectar aparelho", () =>
            {
                bool sent = false;
                try
                {
                    sent = gadgets.Connect(gadget, wanted);
                }
                finally
                {
                    if (!sent)
                        run.Screen(() =>
                        {
                            Failed = Busy;
                            Busy = "";
                            Changed();
                        });
                }
            });
        }
    }
}
