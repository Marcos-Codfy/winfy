using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Casos de uso das antenas: Wi-Fi, Bluetooth e modo avião.</summary>
    sealed class RadioService
    {
        const int Hold = 2500; // uma antena leva mais tempo para obedecer que o volume
        readonly IRadios radios;
        readonly TrayStore store;
        readonly IRunner run;
        readonly Action<string> refuse;
        bool wifiBefore,
            bluetoothBefore;

        /// <param name="refuse">Conta que o computador não aceitou o pedido deste ícone.</param>
        public RadioService(IRadios radios, TrayStore store, IRunner runner, Action<string> refuse)
        {
            this.radios = radios;
            this.store = store;
            run = runner;
            this.refuse = refuse;
        }

        public void Toggle(RadioKind kind)
        {
            bool wifi = kind == RadioKind.Wifi,
                on = !(wifi ? store.State.WifiOn : store.State.BluetoothOn);
            string icon = wifi ? "wifi" : "bluetooth";
            store.Change(
                s =>
                {
                    if (!wifi)
                        s.BluetoothOn = on;
                    else
                        SetWifi(s, on);
                    if (on)
                        s.Airplane = false;
                },
                Hold
            );
            store.Tell(icon, on);
            run.Work("radio " + kind, () =>
            {
                if (!radios.Set(kind, on))
                    refuse(icon);
            });
        }

        /// <summary>Desliga Wi-Fi e Bluetooth juntos; ao sair, religa só o que estava ligado.</summary>
        public void ToggleAirplane()
        {
            bool on = !store.State.Airplane;
            if (on)
            {
                wifiBefore = store.State.WifiOn;
                bluetoothBefore = store.State.BluetoothOn;
            }
            bool wifi = !on && wifiBefore,
                bluetooth = !on && bluetoothBefore;
            store.Change(
                s =>
                {
                    s.Airplane = on;
                    s.BluetoothOn = bluetooth;
                    SetWifi(s, wifi);
                },
                Hold
            );
            store.Tell("plane", on);
            store.Tell("wifi", wifi);
            run.Work("aviao", () =>
            {
                bool ok = radios.Set(RadioKind.Wifi, wifi);
                if (radios.IsOn(RadioKind.Bluetooth).HasValue)
                    ok &= radios.Set(RadioKind.Bluetooth, bluetooth);
                if (!ok)
                    refuse("plane");
            });
        }

        // A internet do cabo ou do celular continua mesmo com o Wi-Fi desligado.
        static void SetWifi(TrayState s, bool on)
        {
            s.WifiOn = on;
            if (on || s.Link != NetLink.None && s.Link != NetLink.Wifi)
                return;
            s.Connected = false;
            s.Link = NetLink.None;
        }
    }
}
