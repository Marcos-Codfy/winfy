using System;
using Winfy.Tray.Application;

namespace Winfy.Tray.Presentation
{
    /// <summary>Um painel por vez, aberto a partir de um item de uma ilha. O próximo espera o atual terminar de fechar.</summary>
    sealed class PopupStage : IDisposable
    {
        readonly PaintKit kit;
        readonly GlassMaker glass;
        readonly IRunner run;
        readonly Action wake;
        IslandWindow island;
        PopupWindow popup;
        IPopupView next;
        IslandWindow nextIsland;
        Segment nextFrom;

        /// <summary>O painel acabou de abrir ou de fechar, com o item de onde ele saiu.</summary>
        public event Action<IPopupView, Segment> Opened = delegate { },
            Closed = delegate { };

        public PopupStage(PaintKit kit, GlassMaker glass, IRunner run, Action wake)
        {
            this.kit = kit;
            this.glass = glass;
            this.run = run;
            this.wake = wake;
        }

        /// <summary>Nulo sem painel na tela. Também existe enquanto o painel fecha.</summary>
        public PopupWindow Window
        {
            get { return popup; }
        }

        /// <summary>Item sob o ponteiro, para a linha de ajuda do painel.</summary>
        public Widget Over()
        {
            return popup == null ? null : popup.Over;
        }

        public bool IsOpenFrom(Segment item)
        {
            return popup != null && !popup.Closing && popup.Source == item;
        }

        /// <summary>Abre, ou fecha se o painel aberto já é o deste item.</summary>
        public void Toggle(IslandWindow from, Segment item, Func<IPopupView> make)
        {
            bool same = IsOpenFrom(item);
            Close();
            if (same)
                return;
            if (popup == null)
                Open(make(), from, item);
            else
                Follow(make(), from, item);
        }

        /// <summary>Troca o conteúdo: fecha este e abre o outro no mesmo lugar.</summary>
        public void Swap(Func<IPopupView> make)
        {
            Follow(make(), island, popup.Source);
            popup.Close();
        }

        void Follow(IPopupView view, IslandWindow from, Segment item)
        {
            next = view;
            nextIsland = from;
            nextFrom = item;
        }

        void Open(IPopupView view, IslandWindow from, Segment item)
        {
            island = from;
            popup = new PopupWindow(kit, glass, () => run.Now, wake, Ended);
            var live = view as ILiveView;
            if (live != null)
                live.Start();
            popup.Open(view, item, from.Origin(item), from.Pane, from.Monitor, from.Pane.Height / 44f);
            Opened(view, item);
            from.Wake();
        }

        public void Close()
        {
            if (popup != null)
                popup.Close();
        }

        /// <summary>Fecha só se o painel saiu desta ilha.</summary>
        public void CloseFrom(IslandWindow from)
        {
            if (island == from)
                Close();
        }

        void Ended()
        {
            var old = popup;
            popup = null;
            var live = old.View as ILiveView;
            if (live != null)
                live.Stop();
            Closed(old.View, old.Source);
            run.Screen(old.Dispose); // depois que o quadro em curso terminar
            island.Wake();
            if (next != null)
            {
                var view = next;
                next = null;
                Open(view, nextIsland, nextFrom);
            }
            else
                run.Screen(() => GC.Collect()); // as imagens do painel não ficam ocupando memória
        }

        public void Refill()
        {
            if (popup != null)
                popup.Refill();
        }

        /// <summary>Atualiza o painel se o conteúdo dele for deste tipo.</summary>
        public void Refresh<T>()
        {
            if (popup != null && popup.View is T)
                popup.Refill();
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            var live = popup == null || popup.Closing ? null : popup.View as ILiveView;
            if (live != null)
                live.Tick();
        }

        public bool Frame()
        {
            return popup != null && popup.Frame();
        }

        public void Dispose()
        {
            if (popup != null)
                popup.Dispose();
        }
    }
}
