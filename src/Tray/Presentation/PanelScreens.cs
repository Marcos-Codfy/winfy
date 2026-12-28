using System;
using Winfy.Tray.Application;

namespace Winfy.Tray.Presentation
{
    /// <summary>Cria cada tela da bandeja e liga uma à outra.</summary>
    sealed class PanelScreens
    {
        readonly TrayService pc;
        readonly HiddenService hidden;
        readonly TrayLists lists;
        readonly PopupStage stage;
        readonly Func<int> clock;

        public PanelScreens(TrayService pc, HiddenService hidden, TrayLists lists, PopupStage stage, Func<int> clock)
        {
            this.pc = pc;
            this.hidden = hidden;
            this.lists = lists;
            this.stage = stage;
            this.clock = clock;
        }

        public IPopupView Panel()
        {
            return new PanelView(
                pc,
                stage.Over,
                new PanelLinks
                {
                    Project = () => stage.Swap(() => new ProjectView(pc, Back)),
                    Wifi = () => stage.Swap(() => new WifiView(lists.Wifi, pc, clock, Back, stage.Refill, stage.Close)),
                    Bluetooth = () => stage.Swap(() => new GadgetView(lists.Gadgets, pc, clock, Back, stage.Refill, stage.Close)),
                    Sound = () => stage.Swap(() => new SoundView(lists.Sound, pc, clock, Back, stage.Close)),
                },
                stage.Close
            );
        }

        void Back()
        {
            stage.Swap(Panel);
        }

        public IPopupView Programs()
        {
            return new HiddenView(
                hidden,
                stage.Over,
                (icon, menu) =>
                {
                    stage.Close();
                    hidden.Press(icon, menu);
                },
                () => Leave(ShellTarget.TrayIcons)
            );
        }

        public IPopupView Calendar(Func<DateTime> today)
        {
            return new CalendarView(today, clock, stage.Refill, () => Leave(ShellTarget.Notifications));
        }

        void Leave(ShellTarget to)
        {
            stage.Close();
            pc.Open(to);
        }
    }
}
