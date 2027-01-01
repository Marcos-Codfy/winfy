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
        readonly TrayReadings read;
        readonly IRunner run;
        readonly TrayStore store;
        readonly MediaService media;
        int polls;
        bool panel,
            wifiBefore,
            bluetoothBefore;

        public TrayState State
        {
            get { return store.State; }
        }

        /// <summary>Algo mudou: redesenhar.</summary>
        public event Action Changed
        {
            add { store.Changed += value; }
            remove { store.Changed -= value; }
        }

        /// <summary>Um ícone tem o que contar: nome e se ligou.</summary>
        public event Action<string, bool> Told
        {
            add { store.Told += value; }
            remove { store.Told -= value; }
        }

        /// <summary>O computador não aceitou o pedido deste ícone.</summary>
        public event Action<string> Refused
        {
            add { store.Refused += value; }
            remove { store.Refused -= value; }
        }

        /// <param name="mediaRunner">Fila do player, separada para o clique não esperar os outros aparelhos.</param>
        public TrayService(TrayDevices devices, IRunner runner, IRunner mediaRunner)
        {
            pc = devices;
            read = new TrayReadings(devices);
            run = runner;
            store = new TrayStore(runner);
            media = new MediaService(devices.Media, devices.MediaKeys, store, mediaRunner);
            pc.Volume.Changed += () => store.Read("som", read.Volume);
        }

        /// <summary>Uma vez por segundo. O que é lento só é lido de vez em quando ou com o painel aberto.</summary>
        public void Poll()
        {
            store.Read("idioma", read.Keyboard);
            if (polls % 4 == 0)
                store.Read("energia e rede", read.PowerAndNetwork);
            if (polls % 5 == 0)
                store.Read("som", read.Volume);
            if (panel || polls == 0)
                ReadPanel();
            run.Work("arrumar ocultos", pc.Hidden.Tidy);
            polls++;
        }

        public void PanelOpened()
        {
            panel = true;
            ReadPanel();
        }

        void ReadPanel()
        {
            store.Read("painel", read.Panel);
            media.Refresh();
        }

        public void PanelClosed()
        {
            panel = false;
        }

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
            store.Change(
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
            store.Tell(icon, on);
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
            store.Change(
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
            store.Tell("plane", on);
            store.Tell("wifi", wifi);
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
            store.Tell(icon, now != true);
            if (!State.PanelKnown) // clique antes da primeira leitura: pergunta ao próprio aparelho
            {
                run.Work("chave " + icon, () =>
                {
                    bool? real = device.On;
                    if (!real.HasValue)
                        pc.Shell.Open(settings);
                    else if (!device.Set(!real.Value))
                        Refuse(icon);
                    store.Read("painel", read.Panel);
                });
                return;
            }
            if (!now.HasValue)
            {
                Open(settings);
                return;
            }
            bool on = !now.Value;
            store.Change(s => put(s, on), 2500);
            run.Work("chave " + icon, () =>
            {
                if (!device.Set(on))
                    Refuse(icon);
            });
        }

        public void SetVolume(double level)
        {
            level = Clamp(level);
            bool was = State.Silent;
            store.Change(
                s =>
                {
                    s.Volume = level;
                    if (level > 0)
                        s.Muted = false;
                },
                Hold
            );
            if (was != State.Silent)
                store.Tell("sound", was);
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
            store.Change(s => s.Muted = muted, Hold);
            store.Tell("sound", !muted);
            run.Work("mudo", () => pc.Volume.Muted = muted);
        }

        public void SetBrightness(double level)
        {
            level = Clamp(level);
            store.Change(s => s.Brightness = level, 1500);
            run.Work("brilho", () => pc.Brightness.Level = level);
        }

        public void SetProjection(ProjectMode mode)
        {
            store.Tell("project", true);
            run.Work("projetar", () =>
            {
                pc.Projection.Mode = mode;
                store.Read("painel", read.Panel);
            });
        }

        public void Media(MediaKey key)
        {
            media.Send(key);
        }

        public void Open(ShellTarget target)
        {
            run.Work("abrir", () => pc.Shell.Open(target));
        }

        // O valor real volta, e a tela conta que não deu.
        void Refuse(string icon)
        {
            run.Screen(() =>
            {
                store.Refuse(icon);
                store.Read("painel", read.Panel);
            });
        }

        static double Clamp(double v)
        {
            return Math.Max(0, Math.Min(1, v));
        }
    }
}
