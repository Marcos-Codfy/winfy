using System;
using System.Runtime.InteropServices;
using System.Threading;
using Winfy.Taskbar.Infrastructure;

namespace Winfy.Startup.Infrastructure
{
    /// <summary>
    /// Ao ligar o computador, segura a barra do Windows invisível enquanto as ilhas são montadas, para o modelo padrão não
    /// aparecer antes. O prazo corre em outra linha de execução: mesmo se algo travar, a barra volta.
    /// </summary>
    sealed class Curtain : IDisposable
    {
        /// <summary>Quase invisível. Com zero, o Windows passaria a ignorar a barra ao procurar a janela sob um ponto.</summary>
        public const byte Closed = 1;
        const int Limit = 3000,
            Young = 45000;
        readonly Func<byte> normal;
        readonly object gate = new object();
        Timer deadline;
        bool lifted;

        /// <param name="normalAlpha">Transparência que a barra deve ter quando aparecer.</param>
        public Curtain(Func<byte> normalAlpha)
        {
            normal = normalAlpha;
        }

        public bool Down
        {
            get
            {
                lock (gate)
                    return deadline != null && !lifted;
            }
        }

        /// <summary>A barra acabou de nascer? Numa barra que a pessoa já está usando, a cortina não entra.</summary>
        public static bool IsNew(IntPtr bar)
        {
            uint id;
            GetWindowThreadProcessId(bar, out id);
            try
            {
                using (var p = System.Diagnostics.Process.GetProcessById((int)id))
                    return (DateTime.Now - p.StartTime).TotalMilliseconds < Young;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return false;
            }
        }

        /// <summary>Fecha a cortina, ou a mantém fechada se o Explorer mexeu na transparência.</summary>
        public void Hold()
        {
            lock (gate)
            {
                if (lifted)
                    return;
                if (deadline == null)
                    deadline = new Timer(
                        delegate
                        {
                            Lift();
                        },
                        null,
                        Limit,
                        Timeout.Infinite
                    );
                foreach (IntPtr bar in TaskbarGlass.Bars())
                    if (TaskbarGlass.AlphaOf(bar) > Closed)
                        TaskbarGlass.Set(bar, Closed);
            }
        }

        public void Lift()
        {
            lock (gate)
            {
                if (lifted)
                    return;
                lifted = true;
                if (deadline == null)
                    return;
                deadline.Dispose();
                TaskbarGlass.Set(normal());
            }
        }

        /// <summary>A leitura do fundo guarda e devolve a transparência; se ela terminou depois da cortina, corrige aqui.</summary>
        public void Check()
        {
            lock (gate)
                if (lifted)
                    foreach (IntPtr bar in TaskbarGlass.Bars())
                        if (TaskbarGlass.AlphaOf(bar) == Closed)
                            TaskbarGlass.Set(bar, normal());
        }

        public void Dispose()
        {
            Lift();
            Check();
        }

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    }
}
