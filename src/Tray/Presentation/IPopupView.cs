using System.Drawing;

namespace Winfy.Tray.Presentation
{
    /// <summary>Conteúdo de um painel. Para um painel novo, basta criar outra implementação.</summary>
    interface IPopupView
    {
        string Name { get; }
        SizeF Size { get; } // em "em"
        Widget[] Build(float em, PointF corner);
    }

    /// <summary>Painel com mais de uma página: Esc volta uma antes de fechar.</summary>
    interface IStepBack
    {
        bool StepBack();
    }

    /// <summary>Painel com dados que mudam enquanto ele está aberto, como a lista de redes.</summary>
    interface ILiveView : IPopupView
    {
        void Start();
        void Tick();
        void Stop();
    }
}
