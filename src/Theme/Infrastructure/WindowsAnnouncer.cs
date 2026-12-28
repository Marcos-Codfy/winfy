using System.Threading.Tasks;
using Winfy.Common;
using Winfy.Theme.Application;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Avisa as janelas abertas e o Explorer ao mesmo tempo: cada janela lenta pode segurar o aviso por 0,1 s.</summary>
    sealed class WindowsAnnouncer : IAnnouncer
    {
        readonly IStepLog steps;

        public WindowsAnnouncer(IStepLog steps)
        {
            this.steps = steps;
        }

        public void Changed(bool colors, bool icons)
        {
            var windows = Task.Run(() =>
            {
                if (colors)
                    ShellNotice.Theme();
            });
            if (icons)
                ShellNotice.Icons();
            steps.Mark("Explorer relê os ícones");
            windows.Wait();
            steps.Mark("aviso de cores");
        }
    }
}
