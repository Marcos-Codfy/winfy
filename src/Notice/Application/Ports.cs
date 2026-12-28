using System;

namespace Winfy.Notice.Application
{
    enum NoticeKind
    {
        Volume,
        Brightness,
        Other,
    }

    /// <summary>O aviso que o Windows mostra ao apertar as teclas de volume e brilho.</summary>
    interface INativeNotice : IDisposable
    {
        event Action Shown;
        bool Visible { get; }

        /// <summary>Palpite pelo tamanho do aviso, para quando o valor já está no limite e nada muda.</summary>
        NoticeKind Kind { get; }

        /// <summary>Esconde o do Windows; falso devolve.</summary>
        void Cover(bool on);
    }

    interface IBrightnessEvents : IDisposable
    {
        event Action<double> Changed;
    }

    interface IVolumeKeys
    {
        /// <summary>Uma tecla de volume está ou acabou de ser apertada.</summary>
        bool Pressed { get; }
    }
}
