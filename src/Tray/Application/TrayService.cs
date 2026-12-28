using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>
    /// Casos de uso da bandeja. A tela muda na hora e o computador é acionado em seguida, fora dela;
    /// se ele recusar, o valor real volta e a tela é avisada.
    /// </summary>
    sealed class TrayService
    {
        const int Hold = 900; // depois de um ajuste da pessoa, leituras antigas não puxam o valor de volta
        readonly TrayDevices pc;
        readonly IRunner run;
        int heldUntil,
            polls;
        bool panel,
            known,
            wifiBefore,
            bluetoothBefore;

        public TrayState State { get; private set; }

        /// <summary>Algo mudou: redesenhar.</summary>
        public event Action Changed = delegate { };

        /// <summary>Um ícone tem o que contar: nome e se ligou.</summary>
        public event Action<string, bool> Told = delegate { };

        /// <summary>O computador não aceitou o pedido deste ícone.</summary>
        public event Action<string> Refused = delegate { };

        public TrayService(TrayDevices devices, IRunner runner)
        {
            pc = devices;
            run = runner;
            State = new TrayState();
            heldUntil = run.Now;
            pc.Volume.Changed += () => Read("som", ReadVolume);
        }

        // ---- leituras: cada uma devolve só o que ela mesma altera ----

        /// <summary>Uma vez por segundo. O que é lento só é lido de vez em quando ou com o painel aberto.</summary>
        public void Poll()
        {
            Read("idioma", ReadKeyboard);
            if (polls % 4 == 0)
                Read("energia e rede", ReadPowerAndNetwork);
            if (polls % 5 == 0)
                Read("som", ReadVolume);
            if (panel || polls == 0)
                Read("painel", ReadPanel);
            run.Work("arrumar ocultos", pc.Hidden.Tidy);
            polls++;
        }

        public void PanelOpened()
        {
            panel = true;
            Read("painel", ReadPanel);
        }

        public void PanelClosed()
        {
            panel = false;
        }

        Action<TrayState> ReadKeyboard()
        {
            var r = new TrayState();
            pc.Keyboard.Read(r);
            return s =>
            {
                s.Language = r.Language;
                s.Layout = r.Layout;
            };
        }

        Action<TrayState> ReadVolume()
        {
            double level = pc.Volume.Level;
            bool muted = pc.Volume.Muted;
            return s =>
            {
                s.Volume = level;
                s.Muted = muted;
            };
        }

        Action<TrayState> ReadPowerAndNetwork()
        {
            int battery = pc.Battery.Percent;
            bool charging = pc.Battery.Charging;
            var net = ReadNetwork();
            return s =>
            {
                s.Battery = battery;
                s.Charging = charging;
                net(s);
            };
        }

        Action<TrayState> ReadNetwork()
        {
            var r = new TrayState();
            pc.Network.Read(r);
            return s =>
            {
                s.WifiOn = r.WifiOn;
                s.Connected = r.Connected;
                s.Link = r.Link;
                s.Bars = r.Bars;
                s.Network = r.Network;
            };
        }

        Action<TrayState> ReadPanel()
        {
            var net = ReadNetwork();
            var radios = ReadRadios();
            double light = pc.Brightness.Level;
            bool? saver = pc.EnergySaver.On,
                night = pc.NightLight.On;
            var mode = pc.Projection.Mode;
            var m = new TrayState();
            pc.Media.Read(m);
            return s =>
            {
                s.PanelKnown = true;
                net(s);
                radios(s);
                s.Brightness = light;
                s.Project = mode;
                s.EnergySaver = saver;
                s.NightLight = night;
                s.HasMedia = m.HasMedia;
                s.Playing = m.Playing;
                s.Title = m.Title;
                s.Artist = m.Artist;
                s.Cover = m.Cover;
            };
        }

        Action<TrayState> ReadRadios()
        {
            bool? wifi = pc.Radios.IsOn(RadioKind.Wifi),
                bluetooth = pc.Radios.IsOn(RadioKind.Bluetooth);
            return s =>
            {
                if (wifi.HasValue)
                    s.WifiOn = wifi.Value;
                s.HasBluetooth = bluetooth.HasValue;
                s.BluetoothOn = bluetooth == true;
                if (wifi == true || bluetooth == true)
                    s.Airplane = false;
            };
        }

        void Read(string key, Func<Action<TrayState>> read)
        {
            run.Work("ler " + key, () =>
            {
                int began = run.Now;
                var patch = read();
                run.Screen(() =>
                {
                    if (began - heldUntil >= 0)
                        Take(patch);
                });
            });
        }

        void Take(Action<TrayState> patch)
        {
            TrayState old = State,
                s = old.Copy();
            patch(s);
            State = s;
            bool first = !known;
            known = s.Volume >= 0 || s.Battery >= 0 || s.WifiOn;
            if (!first)
            {
                if (s.WifiOn != old.WifiOn || s.Connected != old.Connected || s.Link != old.Link)
                    Told(NetLinks.Icon(s.Link), s.Connected);
                if (old.Volume >= 0 && Silent(s) != Silent(old))
                    Told("sound", !Silent(s));
                if (s.Charging != old.Charging)
                    Told("battery", true);
                if (old.Layout != "" && (s.Language != old.Language || s.Layout != old.Layout))
                    Told("language", true);
                if (s.Title != old.Title)
                    Told("music", true);
                if (old.EnergySaver.HasValue && s.EnergySaver != old.EnergySaver)
                    Told("leaf", s.EnergySaver == true);
                if (old.NightLight.HasValue && s.NightLight != old.NightLight)
                    Told("night", s.NightLight == true);
            }
            Changed();
        }

        static bool Silent(TrayState s)
        {
            return s.Muted || s.Volume <= 0;
        }

        // ---- ações ----

        public void ToggleWifi()
        {
            SetRadio("wifi", RadioKind.Wifi, !State.WifiOn);
        }

        public void ToggleBluetooth()
        {
            SetRadio("bluetooth", RadioKind.Bluetooth, !State.BluetoothOn);
        }

        // A internet do cabo ou do celular continua mesmo com o Wi-Fi desligado.
        static void WithoutWifi(TrayState s)
        {
            if (s.Link == NetLink.None || s.Link == NetLink.Wifi)
            {
                s.Connected = false;
                s.Link = NetLink.None;
            }
        }

        void SetRadio(string icon, RadioKind kind, bool on)
        {
            Change(
                s =>
                {
                    if (kind == RadioKind.Wifi)
                    {
                        s.WifiOn = on;
                        if (!on)
                            WithoutWifi(s);
                    }
                    else
                        s.BluetoothOn = on;
                    if (on)
                        s.Airplane = false;
                },
                2500
            );
            Told(icon, on);
            run.Work("radio " + kind, () =>
            {
                if (!pc.Radios.Set(kind, on))
                    Refuse(icon);
            });
        }

        /// <summary>Desliga Wi-Fi e Bluetooth juntos; ao sair, religa só o que estava ligado.</summary>
        public void ToggleAirplane()
        {
            bool on = !State.Airplane;
            if (on)
            {
                wifiBefore = State.WifiOn;
                bluetoothBefore = State.BluetoothOn;
            }
            bool wifi = !on && wifiBefore,
                bluetooth = !on && bluetoothBefore;
            Change(
                s =>
                {
                    s.Airplane = on;
                    s.WifiOn = wifi;
                    s.BluetoothOn = bluetooth;
                    if (!wifi)
                        WithoutWifi(s);
                },
                2500
            );
            Told("plane", on);
            Told("wifi", wifi);
            run.Work("aviao", () =>
            {
                bool ok = pc.Radios.Set(RadioKind.Wifi, wifi);
                if (pc.Radios.IsOn(RadioKind.Bluetooth).HasValue)
                    ok &= pc.Radios.Set(RadioKind.Bluetooth, bluetooth);
                if (!ok)
                    Refuse("plane");
            });
        }

        public void ToggleEnergySaver()
        {
            Flip("leaf", pc.EnergySaver, State.EnergySaver, (s, on) => s.EnergySaver = on, ShellTarget.EnergySaver);
        }

        public void ToggleNightLight()
        {
            Flip("night", pc.NightLight, State.NightLight, (s, on) => s.NightLight = on, ShellTarget.NightLight);
        }

        // Se este Windows não deixa ligar por aqui, abre a página certa das Configurações.
        void Flip(string icon, ISwitch device, bool? now, Action<TrayState, bool> put, ShellTarget settings)
        {
            Told(icon, now != true);
            if (!State.PanelKnown) // clique antes da primeira leitura: pergunta ao próprio aparelho
            {
                run.Work("chave " + icon, () =>
                {
                    bool? real = device.On;
                    if (!real.HasValue)
                        pc.Shell.Open(settings);
                    else if (!device.Set(!real.Value))
                        Refuse(icon);
                    Read("painel", ReadPanel);
                });
                return;
            }
            if (!now.HasValue)
            {
                Open(settings);
                return;
            }
            bool on = !now.Value;
            Change(s => put(s, on), 2500);
            run.Work("chave " + icon, () =>
            {
                if (!device.Set(on))
                    Refuse(icon);
            });
        }

        public void SetVolume(double level)
        {
            level = Clamp(level);
            bool was = Silent(State);
            Change(
                s =>
                {
                    s.Volume = level;
                    if (level > 0)
                        s.Muted = false;
                },
                Hold
            );
            if (was != Silent(State))
                Told("sound", was);
            run.Work("volume", () =>
            {
                pc.Volume.Level = level;
                if (level > 0)
                    pc.Volume.Muted = false;
            });
        }

        public void ToggleMute()
        {
            bool muted = !State.Muted;
            Change(s => s.Muted = muted, Hold);
            Told("sound", !muted);
            run.Work("mudo", () => pc.Volume.Muted = muted);
        }

        public void SetBrightness(double level)
        {
            level = Clamp(level);
            Change(s => s.Brightness = level, 1500);
            run.Work("brilho", () => pc.Brightness.Level = level);
        }

        public void SetProjection(ProjectMode mode)
        {
            Told("project", true);
            run.Work("projetar", () =>
            {
                pc.Projection.Mode = mode;
                Read("painel", ReadPanel);
            });
        }

        public void Media(MediaKey key)
        {
            if (key == MediaKey.PlayPause)
                Change(s => s.Playing = !s.Playing, Hold);
            run.Work("midia " + key, () => pc.Media.Send(key));
        }

        public void Open(ShellTarget target)
        {
            run.Work("abrir", () => pc.Shell.Open(target));
        }

        void Change(Action<TrayState> patch, int hold)
        {
            var s = State.Copy();
            patch(s);
            State = s;
            heldUntil = run.Now + hold;
            Changed();
        }

        void Refuse(string icon)
        {
            run.Screen(() =>
            {
                heldUntil = run.Now;
                Refused(icon);
                Read("painel", ReadPanel);
            });
        }

        static double Clamp(double v)
        {
            return Math.Max(0, Math.Min(1, v));
        }
    }
}
