namespace Winfy.Tray.Domain
{
    enum WifiSafety
    {
        Open,
        Password,
        Company,
    } // Company: pede usuário e certificado, quem trata é o Windows

    sealed class WifiNetwork
    {
        public string Name = "";
        public int Bars; // 0 a 4
        public int Power = -100; // força em dBm: quanto mais perto de zero, melhor

        /// <summary>Abaixo disto a conexão quase nunca se sustenta.</summary>
        public bool Weak
        {
            get { return Power < -77 && !Connected && !Known; }
        }
        public WifiSafety Safety;
        public bool Known,
            Connected;
        public int Method; // forma de autenticação informada pelo Windows
    }

    enum GadgetKind
    {
        Other,
        Sound,
        Mouse,
        Keyboard,
        Phone,
        Computer,
    }

    /// <summary>Aparelho Bluetooth já pareado.</summary>
    sealed class Gadget
    {
        public string Id = "",
            Name = "",
            Container = "";
        public GadgetKind Kind;
        public bool Connected;
        public int Battery = -1; // -1: o aparelho não informa

        /// <summary>Só aparelhos de som aceitam conectar por comando; mouse e teclado se conectam sozinhos.</summary>
        public bool CanConnect;
    }

    /// <summary>Alto-falante, fone ou monitor por onde o som sai.</summary>
    sealed class SoundOutput
    {
        public string Id = "",
            Name = "",
            Device = "";
        public bool Current;
    }

    /// <summary>Volume de um programa que está usando o som.</summary>
    sealed class AppSound
    {
        public string Id = "",
            Name = "";
        public double Level;
        public bool Muted;
    }
}
