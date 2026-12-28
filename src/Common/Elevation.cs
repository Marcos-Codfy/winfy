using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace Winfy.Common
{
    /// <summary>Permissão de administrador. A pasta padrão e os atalhos de todos os usuários pedem; o resto funciona sem.</summary>
    static class Elevation
    {
        public static readonly bool IsAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        /// <summary>Abre outra cópia do Winfy como administrador. Falso se a pessoa recusar o pedido do Windows.</summary>
        /// <param name="code">Resultado da cópia, quando foi pedido um comando.</param>
        public static bool Restart(string[] args, out int code)
        {
            code = 0;
            try
            {
                var p = Process.Start(
                    new ProcessStartInfo(AppPaths.Program, string.Join(" ", args)) { Verb = "runas", UseShellExecute = true }
                );
                if (args.Length > 0)
                {
                    p.WaitForExit();
                    code = p.ExitCode;
                }
                return true;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
}
