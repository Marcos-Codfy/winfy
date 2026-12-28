using System;
using System.Drawing;

namespace Winfy.Wheel.Application
{
    /// <summary>Aviso curto na tela.</summary>
    interface ISay
    {
        void Say(string title, string detail);
    }

    /// <summary>A pessoa aponta algo na tela. Sem escolha (Esc), "done" não é chamado.</summary>
    interface IPicker
    {
        void Area(Action<Bitmap> done);
        void Color(Action<Color> done);
    }

    interface IClipboard
    {
        void Put(string text);
    }

    /// <summary>Teclas que abrem e fecham as roletas.</summary>
    interface IShortcuts : IDisposable
    {
        event Action Tools;
        event Action Convert;
        event Action Escape;

        /// <summary>Confere se o atalho vale com o programa que está na frente.</summary>
        void Check();
    }

    /// <summary>Arquivos arrastados sobre uma janela do Winfy.</summary>
    interface IFileDrop : IDisposable
    {
        event Action<string[]> Entered;
        event Action Left;
        event Action<Point> Dropped;

        /// <summary>Ponteiro na tela. Verdadeiro se soltar ali faz algo.</summary>
        Func<Point, bool> Over { get; set; }
    }
}
