using System;
using System.Threading;
using System.Threading.Tasks;

namespace Winfy.Common
{
    /// <summary>Trabalho fora da janela, para ela não congelar. As APIs do Explorer pedem uma linha de execução STA.</summary>
    static class StaTask
    {
        public static Task Run(Action work)
        {
            var done = new TaskCompletionSource<bool>();
            var thread = new Thread(() =>
            {
                try
                {
                    work();
                    done.SetResult(true);
                }
                catch (Exception ex)
                {
                    done.SetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return done.Task;
        }
    }
}
