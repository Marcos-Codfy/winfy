using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    enum WifiAccess
    {
        Ready,
        NoLocation,
        NoCard,
    }

    enum WifiResult
    {
        Connected,
        WrongPassword,
        Failed,
        Dropped,
    }

    interface IWifi
    {
        /// <summary>Sem a permissão de localização, o Windows não informa as redes.</summary>
        WifiAccess Access { get; }
        WifiNetwork[] Read();
        void Scan();

        /// <param name="password">Nulo para uma rede salva ou aberta. Quem guarda a senha é o Windows.</param>
        bool Connect(WifiNetwork network, string password, bool automatic);
        void Disconnect();
        void Forget(string name);

        /// <summary>Fim de uma tentativa, com o nome da rede.</summary>
        event Action<string, WifiResult> Ended;
        event Action Scanned;
    }

    interface IGadgets
    {
        Gadget[] Read();
        bool Connect(Gadget gadget, bool on);
    }

    interface IOutputs
    {
        SoundOutput[] Read();
        bool Choose(string id);
    }

    interface IAppSounds
    {
        AppSound[] Read();
        void Set(string id, double level, bool muted);
    }

    /// <summary>As listas que abrem a partir do painel.</summary>
    sealed class TrayLists
    {
        public WifiService Wifi;
        public GadgetService Gadgets;
        public SoundService Sound;
    }
}
