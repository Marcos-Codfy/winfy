using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using Winfy.Startup.Application;

namespace Winfy.Startup.Infrastructure
{
    /// <summary>
    /// Tarefa do Agendador do Windows no login deste usuário. A lista comum de inicialização só é lida depois que o
    /// Explorer termina de carregar, dezenas de segundos mais tarde.
    /// </summary>
    sealed class LoginTask : ILoginStart
    {
        const string Name = "Winfy Barra";

        public void Set(string program, string arguments)
        {
            string file = Path.Combine(Path.GetTempPath(), "winfy-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(file, Xml(WindowsIdentity.GetCurrent().Name, program, arguments), Encoding.Unicode);
                Run("/create /f /tn \"" + Name + "\" /xml \"" + file + "\"", true);
            }
            finally
            {
                File.Delete(file);
            }
        }

        public void Remove()
        {
            Run("/delete /f /tn \"" + Name + "\"", false);
        } // sem a tarefa, não há o que apagar

        /// <summary>Prioridade 4: a normal. Sem ela o Agendador usa a 7, abaixo da dos outros programas.</summary>
        public static string Xml(string user, string program, string arguments)
        {
            string who = SecurityElement.Escape(user);
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
                + "<RegistrationInfo><Description>Abre as ilhas da barra de tarefas do Winfy junto com o Windows.</Description></RegistrationInfo>"
                + "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>"
                + who
                + "</UserId></LogonTrigger></Triggers>"
                + "<Principals><Principal id=\"Author\"><UserId>"
                + who
                + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>"
                + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>"
                + "<AllowHardTerminate>false</AllowHardTerminate><IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>"
                + "<Actions Context=\"Author\"><Exec><Command>"
                + SecurityElement.Escape(program)
                + "</Command><Arguments>"
                + SecurityElement.Escape(arguments)
                + "</Arguments></Exec></Actions></Task>";
        }

        static void Run(string arguments, bool must)
        {
            var how = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            };
            using (var p = Process.Start(how))
            {
                string error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (must && p.ExitCode != 0)
                    throw new InvalidOperationException("O Windows não aceitou a abertura rápida da barra: " + error.Trim());
            }
        }
    }
}
