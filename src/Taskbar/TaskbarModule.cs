using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Winfy.Common;
using Winfy.Notice.Infrastructure;
using Winfy.Taskbar.Infrastructure;
using Winfy.Taskbar.Presentation;

namespace Winfy.Taskbar
{
    /// <summary>Abre o processo da barra e o vigia que protege a barra se ele for encerrado à força.</summary>
    static class TaskbarModule
    {
        const int Young = 10000;

        /// <summary>Fica aberto enquanto alguma opção da barra depender dele. Sem nenhuma, só confere a transparência.</summary>
        public static void Run(string dataDir)
        {
            var files = new BarFiles(dataDir);
            if (!files.Needed)
            {
                TaskbarGlass.AtLogin(files.Alpha);
                return;
            }
            bool first;
            using (new Mutex(true, "WinfyBarra", out first))
            {
                if (!first)
                    return;
                SetProcessDpiAwarenessContext(new IntPtr(-4)); // cada monitor na sua escala
                using (var me = Process.GetCurrentProcess())
                    Open("--vigia " + me.Id);
                var log = new ErrorLog(dataDir);
                var host = new TaskbarHost(dataDir, log.Write);
                try
                {
                    System.Windows.Forms.Application.Run(host);
                }
                finally
                {
                    host.Clear();
                }
            }
        }

        /// <summary>
        /// Espera o processo da barra terminar. Se foi encerrado à força, devolve a barra inteira na hora, para nenhum ícone
        /// ficar cortado, e abre de novo.
        /// </summary>
        public static void Guard(string dataDir, int id)
        {
            var clock = Stopwatch.StartNew();
            var files = new BarFiles(dataDir);
            try
            {
                using (var p = Process.GetProcessById(id))
                    p.WaitForExit();
            }
            catch (ArgumentException) { } // já terminou
            WindowsNotice.Release();
            TaskbarGlass.Repair(files.Alpha);
            if (!files.Needed)
                return; // desligado pelo próprio Winfy, que já arrumou a barra
            BarCut.RemoveAll();
            if (clock.ElapsedMilliseconds > Young)
                Open("--barra"); // caindo logo ao abrir: não insiste
        }

        static void Open(string arguments)
        {
            Process.Start(new ProcessStartInfo(AppPaths.Program, arguments) { UseShellExecute = false }).Dispose();
        }

        [DllImport("user32.dll")]
        static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    }
}
