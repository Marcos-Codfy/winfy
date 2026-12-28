using System;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Winfy.App.Application;
using Winfy.App.Infrastructure;
using Winfy.App.Presentation;
using Winfy.Common;
using Winfy.Pointer.Infrastructure;
using Winfy.Startup.Infrastructure;
using Winfy.Taskbar;
using Winfy.Taskbar.Infrastructure;
using Winfy.Theme.Application;
using Winfy.Theme.Infrastructure;

namespace Winfy
{
    /// <summary>
    /// Entrada do programa e montagem das dependências. Sem argumentos, abre a janela.
    /// --aplicar ponteiro|windows     aplica a combinação salva e fecha
    /// --restaurar ponteiro|windows   volta ao original e fecha
    /// --barra                        cuida da barra de tarefas em segundo plano; é o que abre com o Windows
    /// --vigia PROCESSO               protege a barra se o processo acima for encerrado à força
    /// --tela SEÇÃO ARQUIVO.png [LARGURA ALTURA]   grava uma imagem da seção, sem alterar nada ("barra@claro" usa o modo claro)
    /// </summary>
    static class Program
    {
        const int Failed = 1,
            AlreadyOpen = 2;
        static string data;
        static ErrorLog log;

        [STAThread]
        static int Main(string[] args)
        {
            data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".winfy");
            Directory.CreateDirectory(data);
            log = new ErrorLog(data);
            WarmUp(args.Length == 0 ? "janela" : args[0].TrimStart('-'));

            switch (args.FirstOrDefault())
            {
                case "--vigia":
                    TaskbarModule.Guard(data, int.Parse(args[1]));
                    return 0;
                case "--barra":
                    return RunTaskbar();
                case "--tela":
                    return ShowWindow(args);
            }
            int code;
            if (!Elevation.IsAdmin && Elevation.Restart(args, out code))
                return code;
            bool first;
            using (new Mutex(true, "Winfy", out first))
            {
                if (!first)
                {
                    SetForegroundWindow(FindWindow(null, "Winfy"));
                    return AlreadyOpen;
                }
                return args.FirstOrDefault() == "--restaurar" ? Restore(args.Last()) : ShowWindow(args);
            }
        }

        // O .NET guarda o que foi usado e, na próxima vez, prepara tudo em paralelo: o primeiro clique não espera.
        static void WarmUp(string mode)
        {
            string dir = Path.Combine(data, "preparo");
            Directory.CreateDirectory(dir);
            ProfileOptimization.SetProfileRoot(dir);
            ProfileOptimization.StartProfile(mode);
        }

        // Roda em segundo plano: erro vai para o registro, sem janela de aviso.
        static int RunTaskbar()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            try
            {
                TaskbarModule.Run(data);
                return 0;
            }
            catch (Exception ex)
            {
                log.Write(ex);
                return Failed;
            }
        }

        static int Restore(string part)
        {
            try
            {
                var services = Compose();
                if (part == ConfigName.Windows)
                    services.Theme.Restore();
                else
                    services.Cursors.Restore();
                return 0;
            }
            catch (Exception ex)
            {
                log.Write(ex);
                return Failed;
            }
        }

        static int ShowWindow(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            var services = Compose();
            if (args.Length == 0)
            {
                Options().Open(); // reabre o processo da barra se ele tiver sido encerrado
                ThreadPool.QueueUserWorkItem(
                    delegate
                    {
                        Options().StartWithWindows();
                    }
                ); // a pasta do Winfy pode ter mudado de lugar
            }
            var form = new MainForm(new WindowOptions(args), services, Path.Combine(data, "webview"));
            Application.Run(form);
            return form.ExitCode;
        }

        static TaskbarOptions Options()
        {
            return new TaskbarOptions(new BarFiles(data), new LoginTask(), log.Write, Elevation.IsAdmin);
        }

        static WindowServices Compose()
        {
            bool admin = Elevation.IsAdmin;
            var steps = new StepLog(data);
            var backups = new BackupFile(data);
            var shortcuts = new ShortcutIcons(data);
            var theme = new ThemeService(
                new ThemeParts
                {
                    Backups = backups,
                    Wallpaper = new WindowsWallpaper(Path.Combine(AppPaths.Folder, "ui", "fundos"), data),
                    Colors = new WindowsColors(),
                    Sets = new IconSet(data),
                    Icons = new WindowsIcons(shortcuts, new RegistryIcons(data, admin), steps),
                    Pins = new StartMenu(data, steps, admin),
                    Terminals = new ITerminalColors[] { new TerminalColors(), new ConsoleColors() },
                    Taskbar = Options(),
                    Announcer = new WindowsAnnouncer(steps),
                    Steps = steps,
                },
                admin
            );
            return new WindowServices
            {
                Cursors = new CursorInstaller(data),
                Theme = theme,
                Computer = new WindowsComputer(data, backups, shortcuts, steps),
                Configs = new ConfigStore(data),
                Steps = steps,
                Log = log.Write,
                Admin = admin,
            };
        }

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);
    }
}
