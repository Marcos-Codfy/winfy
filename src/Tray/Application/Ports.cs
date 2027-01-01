using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>O que a bandeja precisa do computador. Cada interface trata de um assunto só.</summary>
    interface IVolume
    {
        event Action Changed;
        double Level { get; set; }
        bool Muted { get; set; }
    } // Level negativo: sem saída de som

    interface IBrightness
    {
        double Level { get; set; }
    }

    interface IBattery
    {
        int Percent { get; }
        bool Charging { get; }
    }

    interface INetwork
    {
        void Read(TrayState into);
    }

    interface IRadios
    {
        bool? IsOn(RadioKind kind);
        bool Set(RadioKind kind, bool on);
    }

    interface IKeyboard
    {
        void Read(TrayState into);
    }

    interface IMedia
    {
        void Read(TrayState into);

        /// <summary>Falso se nenhum programa aceitou o comando.</summary>
        bool Send(MediaKey key);
    }

    /// <summary>As teclas de música do teclado.</summary>
    interface IMediaKeys
    {
        void Press(MediaKey key);
    }

    /// <summary>Carga dos aparelhos Bluetooth ligados ao computador.</summary>
    interface IGadgetPower
    {
        GadgetPower[] Read();
    }

    interface IProjection
    {
        ProjectMode Mode { get; set; }
    }

    interface IShell
    {
        void Open(ShellTarget target);
    }

    interface ISwitch
    {
        bool? On { get; }
        bool Set(bool on);
    }

    /// <summary>Programas atrás da setinha. Acionar repassa o clique ao programa dono do ícone. Mark anota o programa em uso, que recebe o foco de volta.</summary>
    interface IHiddenIcons
    {
        HiddenIcon[] Read();
        void Press(HiddenIcon icon, bool menu);
        void Tidy();
        void Mark();

        /// <summary>O foco está com a lista do Windows, ou com a barra logo depois que a lista fecha.</summary>
        bool HasFocus { get; }
    }

    /// <summary>Última lista conhecida, guardada entre uma sessão e outra.</summary>
    interface IHiddenMemory
    {
        HiddenIcon[] Load();
        void Save(HiddenIcon[] icons);
    }

    enum RadioKind
    {
        Wifi,
        Bluetooth,
    }

    enum MediaKey
    {
        Previous,
        PlayPause,
        Next,
    }

    enum ShellTarget
    {
        Notifications,
        NextLanguage,
        Screenshot,
        TaskManager,
        Stopwatch,
        Settings,
        NightLight,
        EnergySaver,
        Sound,
        TrayIcons,
        Bluetooth,
        Wifi,
        Location,
    }

    /// <summary>Roda trabalho demorado fora da tela e devolve o resultado para ela.</summary>
    interface IRunner
    {
        /// <summary>Trabalhos com a mesma chave que ainda esperam na fila são trocados pelo mais novo.</summary>
        void Work(string key, Action work);
        void Screen(Action work);
        int Now { get; }
    }

    sealed class TrayDevices
    {
        public IVolume Volume;
        public IBrightness Brightness;
        public IBattery Battery;
        public INetwork Network;
        public IRadios Radios;
        public IKeyboard Keyboard;
        public IMedia Media;
        public IMediaKeys MediaKeys;
        public IGadgetPower Power;
        public IProjection Projection;
        public IShell Shell;
        public IHiddenIcons Hidden;
        public ISwitch EnergySaver,
            NightLight;
    }
}
