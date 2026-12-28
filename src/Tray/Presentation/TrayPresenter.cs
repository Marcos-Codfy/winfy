using System;
using System.Drawing;
using Winfy.Desktop.Application;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>O que a bandeja usa da área de trabalho.</summary>
    sealed class TrayDesk
    {
        public IScreenReader Reader;
        public IMotion Motion;
        public IFrontWatch Front;
    }

    /// <summary>Junta as ilhas, os painéis e os casos de uso. O relógio de quadros só anda enquanto algo se move.</summary>
    sealed class TrayPresenter : IDisposable
    {
        const int Settle = 450; // depois que outra janela se mexe, espera ela parar antes de reler o fundo
        readonly TrayService pc;
        readonly HiddenService hidden;
        readonly IRunner run;
        readonly TrayDesk desk;
        readonly PaintKit kit;
        readonly TrayWindow tray;
        readonly SideClocks clocks;
        readonly PopupStage stage;
        readonly FramePacer pacer;
        readonly IDisposable[] owned;
        readonly Action<Exception> broken;
        int sampleAt;
        string minute = "";
        bool drawing,
            closed;

        public TrayPresenter(
            TrayLook look,
            TrayService service,
            HiddenService ofHidden,
            TrayLists lists,
            TrayDesk ofDesk,
            IRunner runner,
            Action<Exception> onBroken,
            params IDisposable[] ownedByMe
        )
        {
            pc = service;
            hidden = ofHidden;
            desk = ofDesk;
            run = runner;
            broken = onBroken;
            owned = ownedByMe;
            Widget.Still = !desk.Motion.On;
            kit = new PaintKit(look);
            pacer = new FramePacer(Draw);
            var glass = new GlassMaker(desk.Reader, look);
            stage = new PopupStage(kit, glass, run, Wake);
            var screens = new PanelScreens(pc, hidden, lists, stage, () => run.Now);
            tray = new TrayWindow(
                kit,
                glass,
                () => run.Now,
                Wake,
                () => pc.State,
                steps => pc.SetVolume(Math.Round(Math.Max(0, pc.State.Volume) * 50 + steps) / 50)
            );
            clocks = new SideClocks(() => new ClockWindow(kit, glass, () => run.Now, Wake, () => pc.State), stage, screens);
            ConnectItems(screens);
            ConnectServices(lists);
            stage.Opened += Opened;
            stage.Closed += Closed;
            desk.Front.Changed += BackgroundChanged;
        }

        void ConnectItems(PanelScreens screens)
        {
            tray.Hidden.Run = () =>
            {
                tray.Tell("chevron", true);
                if (stage.Window == null)
                    hidden.Mark();
                stage.Toggle(tray, tray.Hidden, screens.Programs);
            };
            tray.Language.Run = () =>
            {
                tray.Tell("language", true);
                pc.Open(ShellTarget.NextLanguage);
            };
            tray.Status.Run = () =>
            {
                tray.Tell("battery", true);
                stage.Toggle(tray, tray.Status, screens.Panel);
            };
            tray.ClockItem.Run = () => stage.Toggle(tray, tray.ClockItem, () => screens.Calendar(tray.Today));
            foreach (var item in new[] { tray.Hidden, tray.Status, tray.ClockItem })
            {
                var part = item;
                part.IsOn = () => stage.IsOpenFrom(part);
            }
        }

        void ConnectServices(TrayLists lists)
        {
            pc.Changed += () =>
            {
                tray.Arrange();
                tray.Wake();
                stage.Refresh<ILiveView>();
                if (stage.Window != null)
                    stage.Window.Wake();
            };
            pc.Told += (icon, on) =>
            {
                tray.Tell(icon, on);
                if (stage.Window != null)
                    stage.Window.Tell(icon, on);
            };
            pc.Refused += icon =>
            {
                tray.Shake(icon);
                if (stage.Window != null)
                    stage.Window.Shake(icon);
            };
            lists.Wifi.Changed += stage.Refresh<WifiView>;
            lists.Gadgets.Changed += stage.Refresh<GadgetView>;
            lists.Sound.Changed += stage.Refresh<SoundView>;
            hidden.Changed += stage.Refresh<HiddenView>;
            hidden.Settled += () =>
            {
                if (stage.Window != null)
                    stage.Window.Retake(() => hidden.HasFocus);
            };
        }

        void Opened(IPopupView view, Segment from)
        {
            if (view is HiddenView)
            {
                TurnArrow(180);
                stage.Window.Lend();
                hidden.Refresh(); // o painel já está à vista; a lista é conferida por trás
            }
            else if (!(view is CalendarView))
                pc.PanelOpened();
        }

        void Closed(IPopupView view, Segment from)
        {
            pc.PanelClosed();
            if (from == tray.Hidden)
                TurnArrow(0);
        }

        void TurnArrow(double degrees)
        {
            tray.Hidden.Turn.Go(degrees, run.Now, Widget.Still ? 0 : 420, Ease.Spring);
            tray.Wake();
        }

        public bool Visible
        {
            get { return tray.Visible; }
        }

        /// <summary>Chamado pela barra principal: onde a bandeja original está e se a barra está à vista.</summary>
        public void Place(Rectangle area, Rectangle monitor, bool visible)
        {
            if (area.IsEmpty || !visible)
            {
                if (tray.Visible)
                {
                    tray.Hide();
                    stage.CloseFrom(tray);
                }
                return;
            }
            tray.Place(area, monitor);
            if (!tray.Visible)
                tray.Appear();
            if (sampleAt != 0 && run.Now - sampleAt >= 0)
            {
                sampleAt = 0;
                tray.SampleAside(run.Screen, broken);
                clocks.Sample(run, broken);
            }
        }

        /// <summary>Barras dos outros monitores: só o relógio.</summary>
        public void PlaceClock(IntPtr bar, Rectangle area, Rectangle monitor, bool visible)
        {
            clocks.Place(bar, area, monitor, visible);
        }

        public void DropClock(IntPtr bar)
        {
            clocks.Drop(bar);
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            pc.Poll();
            stage.Second();
            Widget.Still = !desk.Motion.On;
            string now = tray.Today().ToString("yyyyMMddHHmm");
            if (now == minute)
                return;
            minute = now;
            tray.Wake();
            clocks.Wake();
        }

        void BackgroundChanged()
        {
            sampleAt = run.Now + Settle;
        }

        void Wake()
        {
            if (!closed)
                pacer.Ask();
        }

        void Draw()
        {
            if (drawing)
                return;
            drawing = true;
            try
            {
                bool moving = tray.Frame() | clocks.Frame() | stage.Frame();
                if (moving && !closed)
                    pacer.Ask();
            }
            catch (Exception ex)
            {
                broken(ex);
            }
            finally
            {
                drawing = false;
            }
        }

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            desk.Front.Dispose();
            pacer.Dispose();
            stage.Dispose();
            clocks.Dispose();
            tray.Dispose();
            kit.Dispose();
            foreach (var d in owned)
                d.Dispose();
        }
    }
}
