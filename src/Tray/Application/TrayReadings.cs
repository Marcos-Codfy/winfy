using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>Leituras dos aparelhos. Cada uma devolve só a mudança que ela mesma faz no estado da bandeja.</summary>
    sealed class TrayReadings
    {
        readonly TrayDevices pc;

        public TrayReadings(TrayDevices devices)
        {
            pc = devices;
        }

        public Action<TrayState> Keyboard()
        {
            var r = new TrayState();
            pc.Keyboard.Read(r);
            return s =>
            {
                s.Language = r.Language;
                s.Layout = r.Layout;
            };
        }

        public Action<TrayState> Volume()
        {
            double level = pc.Volume.Level;
            bool muted = pc.Volume.Muted;
            return s =>
            {
                s.Volume = level;
                s.Muted = muted;
            };
        }

        public Action<TrayState> PowerAndNetwork()
        {
            int battery = pc.Battery.Percent;
            bool charging = pc.Battery.Charging;
            var net = Network();
            return s =>
            {
                s.Battery = battery;
                s.Charging = charging;
                net(s);
            };
        }

        Action<TrayState> Network()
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

        public Action<TrayState> Panel()
        {
            var net = Network();
            var radios = Radios();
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

        Action<TrayState> Radios()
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
    }
}
