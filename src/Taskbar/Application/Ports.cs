using System;
using System.Collections.Generic;
using System.Drawing;
using Winfy.Taskbar.Domain;

namespace Winfy.Taskbar.Application
{
    /// <summary>As barras de tarefas abertas: a principal e uma por monitor extra.</summary>
    interface ITaskbars
    {
        IEnumerable<IntPtr> All { get; }

        /// <summary>A barra principal já está na tela.</summary>
        bool MainShown { get; }

        /// <summary>A barra principal acabou de nascer: a pessoa ainda não a está usando.</summary>
        bool MainIsNew { get; }
    }

    /// <summary>Uma barra de tarefas do Windows. As partes vêm em coordenadas dela.</summary>
    interface ITaskbar
    {
        IntPtr Handle { get; }

        /// <summary>A do monitor principal, a única com a bandeja inteira.</summary>
        bool Main { get; }

        /// <summary>Ainda existe.</summary>
        bool Alive { get; }
        bool Shown { get; }
        byte Alpha { get; }

        /// <summary>Lugar na tela na última medida.</summary>
        Rectangle Area { get; }
        Rectangle Monitor { get; }

        /// <summary>Botão Iniciar na última medida.</summary>
        Rectangle Start { get; }

        /// <summary>Resumo do lugar dos botões e da bandeja: muda quando algum sai do lugar.</summary>
        string Spots { get; }

        /// <summary>Mede de novo. Falso se a barra não tem tamanho.</summary>
        bool Measure();

        /// <summary>Conferência rápida: algo saiu do lugar, sumiu ou ficou coberto desde a conferência anterior.</summary>
        bool Stirred();

        /// <summary>Esta janela é um dos blocos medidos.</summary>
        bool Owns(IntPtr window);

        /// <summary>Esta parte da barra está à vista, sem outra janela na frente.</summary>
        bool OnTop(Rectangle part);
    }

    /// <summary>Recorte da barra do Windows em ilhas. Só aparece o que está dentro delas.</summary>
    interface IBarCut : IDisposable
    {
        bool Done { get; }

        /// <param name="pill">Pontas redondas, iguais às do vidro que fica por cima.</param>
        void Apply(Rectangle[] islands, bool pill, IslandShape shape);

        /// <summary>O Explorer pode trocar o recorte, por exemplo ao mudar a resolução: nesse caso, refaz.</summary>
        void Check();
    }

    /// <summary>Cor que a barra tem na tela perto das pontas de cada ilha.</summary>
    interface IBarTones
    {
        /// <param name="tones">Cores anteriores, esquerda e direita de cada ilha. Voltam iguais quando não dá para ler.</param>
        /// <param name="onTop">Diz se a ilha está à vista: sem isso, a cor lida seria a de outra janela.</param>
        Color[] Read(Rectangle[] islands, Color[] tones, Point origin, float scale, Func<Rectangle, bool> onTop);
    }

    /// <summary>Segura a barra original invisível enquanto as ilhas são montadas.</summary>
    interface ICurtain : IDisposable
    {
        bool Down { get; }

        /// <summary>Fecha a cortina, ou a mantém fechada se o Explorer mexeu na transparência.</summary>
        void Hold();
        void Lift();

        /// <summary>Garante que a barra não ficou invisível depois da cortina.</summary>
        void Check();
    }

    /// <summary>Anota quando cada parte ficou pronta ao abrir.</summary>
    interface IStartClock
    {
        void Mark(string step);
        void Save();
    }
}
