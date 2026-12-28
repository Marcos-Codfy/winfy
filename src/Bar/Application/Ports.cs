using System;
using System.Drawing;

namespace Winfy.Bar.Application
{
    /// <summary>Fotografa o desenho da barra de tarefas e o que está atrás dela, sem fazer a tela esperar.</summary>
    interface IBarCamera : IDisposable
    {
        /// <summary>Áreas com ícones, em coordenadas da barra, e por quanto tempo olhar em ritmo rápido.</summary>
        void Aim(Rectangle[] areas, int liveFor);

        /// <summary>Algo pode mudar em breve. "now" pede um olhar imediato, como ao passar para outro botão.</summary>
        void Expect(int watchFor, bool now);

        /// <summary>Pede a leitura do fundo atrás da barra, sem ela e sem a janela "own".</summary>
        void Sample(Rectangle screenArea, IntPtr own);

        /// <summary>Ícones recortados, do tamanho da barra. Falso se não há novidade.</summary>
        bool Take(ref int[] into, out Size barSize);

        /// <summary>Fundo atrás da barra, ou nulo se não há novidade.</summary>
        int[] TakeBehind(out Rectangle area);
    }

    /// <summary>Resumo do que está atrás da barra. Se ele não mudou, o vidro também não muda.</summary>
    interface IBackdrop
    {
        string Of(Rectangle area, IntPtr bar);
    }
}
