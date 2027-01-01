namespace Winfy.Tray.Domain
{
    enum ProjectMode
    {
        Unknown,
        Internal,
        Clone,
        Extend,
        External,
    }

    /// <summary>O que o computador informa para a bandeja. Valores negativos: não disponível.</summary>
    sealed class TrayState
    {
        public bool WifiOn,
            Connected;
        public NetLink Link;
        public int Bars;
        public string Network = "";
        public double Volume = -1,
            Brightness = -1;
        public bool Muted;

        /// <summary>Sem som: mudo ou com o volume no zero.</summary>
        public bool Silent
        {
            get { return Muted || Volume <= 0; }
        }
        public int Battery = -1;
        public bool Charging;
        public bool HasBluetooth,
            BluetoothOn,
            Airplane;
        public string Language = "",
            Layout = "";

        /// <summary>Fone ou outro aparelho Bluetooth ligado que informa a carga. Vazio e -1 quando não há.</summary>
        public string Gadget = "";
        public int GadgetBattery = -1;
        public bool HasMedia,
            Playing,
            CanNext,
            CanPrevious;
        public string Title = "",
            Artist = "";
        public byte[] Cover;
        public ProjectMode Project;

        /// <summary>Brilho, tela e chaves já foram lidos ao menos uma vez.</summary>
        public bool PanelKnown;
        public bool? EnergySaver,
            NightLight; // nulo: este computador não oferece

        public TrayState Copy()
        {
            return (TrayState)MemberwiseClone();
        }

        /// <summary>Mostra exatamente o mesmo: não há o que redesenhar.</summary>
        public bool Same(TrayState o)
        {
            return WifiOn == o.WifiOn
                && Connected == o.Connected
                && Link == o.Link
                && Bars == o.Bars
                && Network == o.Network
                && Volume == o.Volume
                && Brightness == o.Brightness
                && Muted == o.Muted
                && Battery == o.Battery
                && Charging == o.Charging
                && HasBluetooth == o.HasBluetooth
                && BluetoothOn == o.BluetoothOn
                && Airplane == o.Airplane
                && Language == o.Language
                && Layout == o.Layout
                && Gadget == o.Gadget
                && GadgetBattery == o.GadgetBattery
                && HasMedia == o.HasMedia
                && Playing == o.Playing
                && CanNext == o.CanNext
                && CanPrevious == o.CanPrevious
                && Title == o.Title
                && Artist == o.Artist
                && Cover == o.Cover
                && Project == o.Project
                && PanelKnown == o.PanelKnown
                && EnergySaver == o.EnergySaver
                && NightLight == o.NightLight;
        }

        /// <summary>Quanto cada parte do ícone aparece no estado atual.</summary>
        public double Shown(string icon, string role)
        {
            if (icon == "wifi")
            {
                if (Link == NetLink.Other)
                    return 1;
                if (!WifiOn)
                    return role == "dot" ? .6 : .28;
                int need =
                    role == "w1" ? 2
                    : role == "w2" ? 3
                    : role == "w3" ? 4
                    : 0;
                return !Connected ? (role == "dot" ? 1 : .28)
                    : Bars >= need ? 1
                    : .28;
            }
            if (icon != "sound")
                return 1;
            if (role == "mute")
                return Silent ? 1 : 0;
            if (role == "w1")
                return Silent ? 0 : 1;
            if (role == "w2")
                return Silent || Volume < .45 ? 0 : 1;
            return 1;
        }
    }
}
