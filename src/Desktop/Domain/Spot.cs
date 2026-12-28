using System.Drawing;

namespace Winfy.Desktop.Domain
{
    /// <summary>Um lugar da área de trabalho onde algo do Winfy vai aparecer.</summary>
    struct Spot
    {
        /// <summary>O ponteiro, ou o meio do topo da barra de tarefas.</summary>
        public Point At;

        /// <summary>O monitor inteiro.</summary>
        public Rectangle Screen;

        /// <summary>1 em 100%, 1,5 em 150%.</summary>
        public float Scale;
    }
}
