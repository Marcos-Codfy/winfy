using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Win32;
using Winfy.Common;
using Winfy.Startup.Application;
using Winfy.Taskbar.Infrastructure;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Grava as opções que o processo da barra acompanha e faz esse processo abrir com o Windows.</summary>
    sealed class TaskbarOptions : ITaskbarOptions
    {
        public const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run",
            RunName = "Winfy";
        const string Command = "--barra";
        const int Notice = 1300; // o processo da barra confere os arquivos a cada segundo
        readonly BarFiles files;
        readonly ILoginStart login;
        readonly Action<Exception> log;
        readonly bool admin;
        Stopwatch islandsOff;

        public TaskbarOptions(BarFiles files, ILoginStart atLogin, Action<Exception> log, bool admin)
        {
            this.files = files;
            login = atLogin;
            this.log = log;
            this.admin = admin;
        }

        public void Apply(ThemeRequest r, string iconDir)
        {
            SharedFile.Put(files.Alpha, r.TaskbarAlpha.ToString());
            TaskbarGlass.Set(r.TaskbarAlpha);
            SharedFile.Put(files.Tray, r.Islands ? r.Tray : null);
            SharedFile.Put(files.Apps, r.Islands ? r.BarLook : null);
            SharedFile.Put(files.Notices, r.Notices);
            SharedFile.Put(files.Wheels, r.Wheels);
            if (r.Islands)
                SharedFile.Put(files.Islands, "1");
            else
            {
                RemoveIslands();
                Uncut();
            }
            if (r.StartIcon && iconDir != null)
                SharedFile.Put(files.StartIcon, IconSet.Largest(Path.Combine(iconDir, "iniciar.ico")));
            else
                File.Delete(files.StartIcon);
            using (var k = Registry.CurrentUser.CreateSubKey(Run))
                if (files.Needed)
                    k.SetValue(RunName, "\"" + AppPaths.Program + "\" " + Command);
                else
                    k.DeleteValue(RunName, false);
            StartWithWindows();
            Open();
        }

        public void TurnOff()
        {
            RemoveIslands();
            foreach (string file in new[] { files.StartIcon, files.Tray, files.Apps, files.Notices, files.Wheels })
                File.Delete(file);
        }

        void RemoveIslands()
        {
            islandsOff = File.Exists(files.Islands) ? Stopwatch.StartNew() : null;
            File.Delete(files.Islands);
        }

        public void Uncut()
        {
            if (islandsOff == null)
                return;
            Thread.Sleep((int)Math.Max(0, Notice - islandsOff.ElapsedMilliseconds));
            BarCut.RemoveAll(); // garante a barra inteira mesmo se o processo não estiver aberto
            islandsOff = null;
        }

        public void Opaque()
        {
            File.Delete(files.Alpha); // antes de desligar, para o processo da barra não refazer a transparência
            TaskbarGlass.Set(255);
        }

        /// <summary>
        /// A tarefa do Agendador abre a barra junto com o Windows. A entrada comum de inicialização continua como reserva: se
        /// a tarefa já abriu, a segunda cópia sai sozinha.
        /// </summary>
        public void StartWithWindows()
        {
            if (!admin)
                return; // sem permissão fica só a entrada comum
            try
            {
                if (files.Needed)
                    login.Set(AppPaths.Program, Command);
                else
                    login.Remove();
            }
            catch (InvalidOperationException ex)
            {
                log(ex);
            }
        }

        /// <summary>Abre o processo da barra, se alguma opção precisar. Se já estiver aberto, a segunda cópia sai.</summary>
        public void Open()
        {
            if (files.Needed)
                ShellCom.StartAsUser(AppPaths.Program, Command);
        }
    }
}
