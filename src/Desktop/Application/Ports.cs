using System;
using System.Drawing;
using Winfy.Desktop.Domain;

namespace Winfy.Desktop.Application
{
    /// <summary>Lê o que está na tela, sem a própria janela aparecer na leitura.</summary>
    interface IScreenReader
    {
        /// <param name="own">Janela a deixar de fora, ou zero se ela ainda não está na tela.</param>
        /// <returns>Pontos em 0xRRGGBB, ou nulo com a tela bloqueada.</returns>
        int[] Read(Rectangle area, IntPtr own);
    }

    /// <summary>Fotografa a tela como ela está.</summary>
    interface IScreenPhoto
    {
        Bitmap Take(Rectangle area);
    }

    /// <summary>Opção "efeitos de animação" do Windows.</summary>
    interface IMotion
    {
        bool On { get; }
    }

    /// <summary>Onde as janelas do Winfy devem nascer.</summary>
    interface IPlaces
    {
        /// <summary>Logo acima da barra de tarefas principal.</summary>
        Spot Bar { get; }
        Spot Pointer { get; }
    }

    /// <summary>Janela que recebe o teclado.</summary>
    interface IFocus
    {
        IntPtr Front { get; }

        /// <summary>Devolve o teclado a uma janela, se ela ainda existir.</summary>
        void Give(IntPtr window);
    }

    /// <summary>O mouse da pessoa.</summary>
    interface IPointer
    {
        /// <summary>Lugar na tela, ou nulo com a tela bloqueada.</summary>
        Point? At { get; }
        bool LeftDown { get; }

        /// <summary>Qualquer um dos dois botões: pode haver um arquivo sendo arrastado.</summary>
        bool Holding { get; }

        /// <summary>Balança o ponteiro um ponto: o Windows só nota uma janela nova quando ele se mexe.</summary>
        void Nudge();
    }

    /// <summary>Avisa quando outra janela vem para a frente ou para de ser arrastada: o fundo atrás do vidro pode ter mudado.</summary>
    interface IFrontWatch : IDisposable
    {
        event Action Changed;
    }
}
