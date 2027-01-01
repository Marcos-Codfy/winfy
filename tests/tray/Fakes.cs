using System;
using System.Collections.Generic;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Tests
{
    /// <summary>Aparelhos de mentira: guardam o que receberam e podem recusar um pedido.</summary>
    sealed class FakePc
        : IVolume,
            IBrightness,
            IBattery,
            INetwork,
            IRadios,
            IKeyboard,
            IMedia,
            IMediaKeys,
            IGadgetPower,
            IProjection,
            IShell,
            IHiddenIcons,
            IHiddenMemory
    {
        public event Action Changed = delegate { };
        public double Sound = .6,
            Light = .5;
        public bool Mute,
            Refuse,
            NoBluetooth;
        public Dictionary<RadioKind, bool> On = new Dictionary<RadioKind, bool>
        {
            { RadioKind.Wifi, true },
            { RadioKind.Bluetooth, false },
        };
        public List<string> Log = new List<string>();
        public string Lang = "POR";
        public int Charge = 82;
        public bool Plug = false;

        double IVolume.Level
        {
            get { return Sound; }
            set
            {
                Sound = value;
                Log.Add("volume " + value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        bool IVolume.Muted
        {
            get { return Mute; }
            set { Mute = value; }
        }
        double IBrightness.Level
        {
            get { return Light; }
            set
            {
                Light = value;
                Log.Add("brilho");
            }
        }
        int IBattery.Percent
        {
            get { return Charge; }
        }
        bool IBattery.Charging
        {
            get { return Plug; }
        }

        void INetwork.Read(TrayState s)
        {
            s.WifiOn = s.Connected = On[RadioKind.Wifi];
            s.Link = s.Connected ? NetLink.Wifi : NetLink.None;
            s.Bars = 4;
            s.Network = "Rede de teste";
            if (Cord != NetLink.None)
            {
                s.Connected = true;
                s.Link = Cord;
            }
        }

        public NetLink Cord = NetLink.None; // internet por fora do Wi-Fi

        bool? IRadios.IsOn(RadioKind k)
        {
            return k == RadioKind.Bluetooth && NoBluetooth ? (bool?)null : On[k];
        }

        bool IRadios.Set(RadioKind k, bool on)
        {
            Log.Add(k + " " + on);
            if (Refuse)
                return false;
            On[k] = on;
            return true;
        }

        void IKeyboard.Read(TrayState s)
        {
            s.Language = Lang;
            s.Layout = "PTB2";
        }

        public bool Song = true,
            Playing = true,
            Deaf; // Deaf: o programa não aceita comandos

        void IMedia.Read(TrayState s)
        {
            if (!Song)
                return;
            s.HasMedia = s.CanNext = true;
            s.Playing = Playing;
            s.Title = "Uma música";
            s.Artist = "Artista";
        }

        bool IMedia.Send(MediaKey key)
        {
            if (Deaf || !Song)
                return false;
            Log.Add(key.ToString());
            if (key == MediaKey.PlayPause)
                Playing = !Playing;
            return true;
        }

        void IMediaKeys.Press(MediaKey key)
        {
            Log.Add("tecla " + key);
        }

        public GadgetPower[] Charges = new GadgetPower[0];

        GadgetPower[] IGadgetPower.Read()
        {
            return Charges;
        }

        ProjectMode mode = ProjectMode.Internal;
        ProjectMode IProjection.Mode
        {
            get { return mode; }
            set { mode = value; }
        }

        void IShell.Open(ShellTarget t)
        {
            Log.Add("abrir " + t);
        }

        public HiddenIcon[] Apps =
        {
            new HiddenIcon { Name = "Um" },
            new HiddenIcon { Name = "Dois" },
        };
        public bool Broken;

        HiddenIcon[] IHiddenIcons.Read()
        {
            if (Broken)
                throw new InvalidOperationException("sem lista");
            return Apps;
        }

        void IHiddenIcons.Press(HiddenIcon i, bool menu)
        {
            Log.Add("oculto " + i.Name + " " + menu);
        }

        void IHiddenIcons.Tidy() { }

        bool IHiddenIcons.HasFocus
        {
            get { return false; }
        }

        void IHiddenIcons.Mark()
        {
            Log.Add("anotou");
        }

        public HiddenIcon[] Kept;
        public int Saves;

        HiddenIcon[] IHiddenMemory.Load()
        {
            return Kept;
        }

        void IHiddenMemory.Save(HiddenIcon[] icons)
        {
            Kept = icons;
            Saves++;
        }

        public FakeSwitch Saver = new FakeSwitch { Now = false },
            Night = new FakeSwitch { Now = false };

        public void Turn(double level)
        {
            Sound = level;
            Changed();
        }

        public TrayDevices All
        {
            get
            {
                return new TrayDevices
                {
                    Volume = this,
                    Brightness = this,
                    Battery = this,
                    Network = this,
                    Radios = this,
                    Keyboard = this,
                    Media = this,
                    MediaKeys = this,
                    Power = this,
                    Projection = this,
                    Shell = this,
                    Hidden = this,
                    EnergySaver = Saver,
                    NightLight = Night,
                };
            }
        }
    }

    sealed class FakeSwitch : ISwitch
    {
        public bool? Now;
        public bool Refuse;
        public bool? On
        {
            get { return Now; }
        }

        public bool Set(bool on)
        {
            if (Refuse)
                return false;
            Now = on;
            return true;
        }
    }

    /// <summary>Fila controlada pelo teste, com relógio próprio.</summary>
    sealed class FakeRunner : IRunner
    {
        readonly List<KeyValuePair<string, Action>> work = new List<KeyValuePair<string, Action>>();
        public int Now { get; set; }

        public void Work(string key, Action a)
        {
            work.RemoveAll(w => w.Key == key);
            work.Add(new KeyValuePair<string, Action>(key, a));
        }

        public void Screen(Action a)
        {
            a();
        }

        public int Waiting
        {
            get { return work.Count; }
        }

        public void Drain()
        {
            while (work.Count > 0)
            {
                var a = work[0].Value;
                work.RemoveAt(0);
                a();
            }
        }
    }
}
