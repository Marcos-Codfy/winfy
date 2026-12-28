using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Tray.Presentation
{
    /// <summary>Junta a ilha, os painéis e os casos de uso. O relógio de quadros só anda enquanto algo se move.</summary>
    sealed class TrayPresenter : IDisposable
    {
        readonly TrayService pc;
        readonly HiddenService hidden;
        readonly TrayLists lists;
        readonly IRunner run;
        readonly PaintKit kit;
        readonly TrayWindow tray;
        readonly FramePacer pacer;
        readonly WinEvent onWindows;
        readonly IntPtr[] hooks;
        readonly IDisposable[] owned;
        PopupWindow popup;
        IPopupView next;
        Segment nextFrom;
        Rectangle screen;
        int sampleAt;
        string minute = "";
        bool drawing,
            closed;
        readonly Action<Exception> broken;

        public TrayPresenter(
            TrayLook look,
            TrayService service,
            HiddenService ofHidden,
            TrayLists ofLists,
            IRunner runner,
            Action<Exception> onBroken,
            params IDisposable[] ownedByMe
        )
        {
            pc = service;
            hidden = ofHidden;
            lists = ofLists;
            run = runner;
            broken = onBroken;
            owned = ownedByMe;
            Widget.Still = !Animations();
            kit = new PaintKit(look);
            pacer = new FramePacer(Draw);
            tray = new TrayWindow(
                kit,
                () => run.Now,
                Wake,
                () => pc.State,
                steps => pc.SetVolume(Math.Round(Math.Max(0, pc.State.Volume) * 50 + steps) / 50)
            );
            tray.Hidden.Run = () =>
            {
                tray.Tell("chevron", true);
                if (popup == null)
                    hidden.Mark();
                Toggle(tray.Hidden, Hidden);
            };
            tray.Language.Run = () =>
            {
                tray.Tell("language", true);
                pc.Open(ShellTarget.NextLanguage);
            };
            tray.Status.Run = () =>
            {
                tray.Tell("battery", true);
                Toggle(tray.Status, Panel);
            };
            tray.ClockPart.Run = () =>
                Toggle(tray.ClockPart, () =>
                    new CalendarView(
                        tray.Today,
                        () => run.Now,
                        Refill,
                        () =>
                        {
                            Close();
                            pc.Open(ShellTarget.Notifications);
                        }
                    )
                );
            foreach (var s in new[] { tray.Hidden, tray.Status, tray.ClockPart })
            {
                var part = s;
                part.IsOn = () => popup != null && !popup.Closing && popup.Source == part;
            }
            pc.Changed += () =>
            {
                tray.Arrange();
                tray.Wake();
                if (popup != null)
                {
                    if (popup.View is ILiveView)
                        popup.Refill();
                    popup.Wake();
                }
            };
            lists.Wifi.Changed += () => Refresh<WifiView>();
            lists.Gadgets.Changed += () => Refresh<GadgetView>();
            lists.Sound.Changed += () => Refresh<SoundView>();
            hidden.Changed += () => Refresh<HiddenView>();
            hidden.Settled += () =>
            {
                if (popup != null)
                    popup.Retake(OverflowWindow.HasFocus);
            };
            pc.Told += (icon, on) =>
            {
                tray.Tell(icon, on);
                if (popup != null)
                    popup.Tell(icon, on);
            };
            pc.Refused += icon =>
            {
                tray.Shake(icon);
                if (popup != null)
                    popup.Shake(icon);
            };
            onWindows = delegate
            {
                sampleAt = run.Now + 450;
            }; // janela trocou ou parou de ser arrastada: o fundo pode ter mudado
            hooks = new[]
            {
                SetWinEventHook(3, 3, IntPtr.Zero, onWindows, 0, 0, 2),
                SetWinEventHook(0xB, 0xB, IntPtr.Zero, onWindows, 0, 0, 2),
            };
        }

        IPopupView Panel()
        {
            return new PanelView(
                pc,
                () => popup == null ? null : popup.Over,
                new PanelLinks
                {
                    Project = () => Swap(() => new ProjectView(pc, Back)),
                    Wifi = () => Swap(() => new WifiView(lists.Wifi, pc, () => run.Now, Back, Refill, Close)),
                    Bluetooth = () => Swap(() => new GadgetView(lists.Gadgets, pc, () => run.Now, Back, Refill, Close)),
                    Sound = () => Swap(() => new SoundView(lists.Sound, pc, () => run.Now, Back, Close)),
                },
                Close
            );
        }

        void Back()
        {
            Swap(Panel);
        }

        void Refill()
        {
            if (popup != null)
                popup.Refill();
        }

        void Refresh<T>()
        {
            if (popup != null && popup.View is T)
                popup.Refill();
        }

        IPopupView Hidden()
        {
            return new HiddenView(
                hidden,
                () => popup == null ? null : popup.Over,
                (icon, menu) =>
                {
                    Close();
                    hidden.Press(icon, menu);
                },
                () =>
                {
                    Close();
                    pc.Open(ShellTarget.TrayIcons);
                }
            );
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

        /// <summary>Chamado pela barra: onde a bandeja original está e se a barra está à vista.</summary>
        public void Place(Rectangle area, bool visible)
        {
            if (area.IsEmpty || !visible)
            {
                if (tray.Visible)
                {
                    tray.Hide();
                    Close();
                }
                return;
            }
            screen = Screen.FromRectangle(area).Bounds;
            tray.Place(area, screen);
            if (!tray.Visible)
            {
                tray.Sample();
                tray.Wake();
                tray.Show();
                tray.Frame();
            }
            int now = run.Now;
            if (sampleAt != 0 && now - sampleAt >= 0)
            {
                sampleAt = 0;
                tray.SampleAside(run.Screen, broken);
            }
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            pc.Poll();
            var live = popup == null || popup.Closing ? null : popup.View as ILiveView;
            if (live != null)
                live.Tick();
            Widget.Still = !Animations();
            string now = tray.Today().ToString("yyyyMMddHHmm");
            if (now != minute)
            {
                minute = now;
                tray.Wake();
            }
        }

        public void BackgroundChanged()
        {
            sampleAt = run.Now + 450;
        }

        void Toggle(Segment from, Func<IPopupView> make)
        {
            if (popup != null && !popup.Closing)
            {
                bool same = popup.Source == from;
                Close();
                if (same)
                    return;
            }
            if (popup != null)
            {
                next = make();
                nextFrom = from;
                return;
            } // espera o anterior terminar de fechar
            Open(make(), from);
        }

        void Swap(Func<IPopupView> make)
        {
            next = make();
            nextFrom = popup.Source;
            popup.Close();
        }

        void Open(IPopupView view, Segment from)
        {
            popup = new PopupWindow(kit, () => run.Now, Wake, Closed);
            bool programs = view is HiddenView;
            if (!(view is CalendarView || programs))
                pc.PanelOpened();
            var live = view as ILiveView;
            if (live != null)
                live.Start();
            popup.Open(view, from, tray.Origin(from), tray.Glass, screen, tray.Glass.Height / 44f);
            if (programs)
            {
                TurnArrow(180);
                popup.Lend();
                hidden.Refresh();
            } // o painel já está à vista; a lista é conferida por trás
            tray.Wake();
        }

        void Close()
        {
            if (popup != null)
                popup.Close();
        }

        void Closed()
        {
            var old = popup;
            popup = null;
            pc.PanelClosed();
            var live = old.View as ILiveView;
            if (live != null)
                live.Stop();
            if (old.Source == tray.Hidden)
                TurnArrow(0);
            run.Screen(old.Dispose); // depois que o quadro em curso terminar
            tray.Wake();
            if (next != null)
            {
                var view = next;
                next = null;
                Open(view, nextFrom);
            }
            else
                run.Screen(() =>
                {
                    GC.Collect();
                }); // as imagens do painel não ficam ocupando memória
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
                bool moving = tray.Frame();
                if (popup != null)
                    moving |= popup.Frame();
                if (closed)
                    return;
                if (moving)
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

        static bool Animations()
        {
            bool on = true;
            SystemParametersInfo(0x1042, 0, ref on, 0);
            return on;
        }

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            foreach (var h in hooks)
                UnhookWinEvent(h);
            pacer.Dispose();
            if (popup != null)
                popup.Dispose();
            tray.Dispose();
            kit.Dispose();
            foreach (var d in owned)
                d.Dispose();
        }

        delegate void WinEvent(IntPtr hook, uint kind, IntPtr window, int item, int child, uint thread, uint time);

        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(
            uint first,
            uint last,
            IntPtr module,
            WinEvent callback,
            uint process,
            uint thread,
            uint flags
        );

        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(int action, int value, [MarshalAs(UnmanagedType.Bool)] ref bool result, int flags);
    }
}
