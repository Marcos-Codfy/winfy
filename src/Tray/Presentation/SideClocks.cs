using System;
using System.Collections.Generic;
using System.Drawing;
using Winfy.Tray.Application;

namespace Winfy.Tray.Presentation
{
    /// <summary>Relógios de vidro das barras dos outros monitores, um por barra.</summary>
    sealed class SideClocks : IDisposable
    {
        readonly Dictionary<IntPtr, ClockWindow> clocks = new Dictionary<IntPtr, ClockWindow>();
        readonly Func<ClockWindow> make;
        readonly PopupStage stage;
        readonly PanelScreens screens;

        public SideClocks(Func<ClockWindow> make, PopupStage stage, PanelScreens screens)
        {
            this.make = make;
            this.stage = stage;
            this.screens = screens;
        }

        /// <param name="area">Lugar do relógio original na tela; vazio quando a barra não tem um.</param>
        public void Place(IntPtr bar, Rectangle area, Rectangle monitor, bool visible)
        {
            ClockWindow w;
            bool known = clocks.TryGetValue(bar, out w);
            if (area.IsEmpty || !visible)
            {
                if (known && w.Visible)
                {
                    stage.CloseFrom(w);
                    w.Hide();
                }
                return;
            }
            if (!known)
                clocks[bar] = w = Create();
            w.Place(area, monitor);
            if (!w.Visible)
                w.Appear();
        }

        ClockWindow Create()
        {
            var w = make();
            w.ClockItem.Run = () => stage.Toggle(w, w.ClockItem, () => screens.Calendar(w.Today));
            w.ClockItem.IsOn = () => stage.IsOpenFrom(w.ClockItem);
            return w;
        }

        /// <summary>A barra deixou de existir, como ao desligar um monitor.</summary>
        public void Drop(IntPtr bar)
        {
            ClockWindow w;
            if (!clocks.TryGetValue(bar, out w))
                return;
            clocks.Remove(bar);
            stage.CloseFrom(w);
            w.Dispose();
        }

        public void Wake()
        {
            foreach (var w in clocks.Values)
                w.Wake();
        }

        public void Sample(IRunner run, Action<Exception> failed)
        {
            foreach (var w in clocks.Values)
                w.SampleAside(run.Screen, failed);
        }

        public bool Frame()
        {
            bool moving = false;
            foreach (var w in clocks.Values)
                moving |= w.Frame();
            return moving;
        }

        public void Dispose()
        {
            foreach (var w in clocks.Values)
                w.Dispose();
            clocks.Clear();
        }
    }
}
