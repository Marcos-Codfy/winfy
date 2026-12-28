using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Winfy.App.Application;
using Winfy.App.Infrastructure;
using Winfy.Common;
using Winfy.Theme.Domain;

namespace Winfy.App.Presentation
{
    /// <summary>Janela única: mostra as páginas e entrega os pedidos delas aos serviços.</summary>
    sealed class MainForm : Form
    {
        const string Host = "winfy.example";

        // Sem o processo extra de vídeo, gasta uns 110 MB a menos. As outras opções mantêm o ritmo com a janela coberta.
        const string BrowserOptions =
            "--in-process-gpu --disable-features=CalculateNativeWinOcclusion --disable-backgrounding-occluded-windows --disable-renderer-backgrounding";
        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        readonly WindowOptions options;
        readonly WindowServices services;
        readonly string browserDir;
        Catalog catalog;
        bool busy; // aplicando ou restaurando: a janela não fecha no meio
        public int ExitCode { get; private set; }

        public MainForm(WindowOptions options, WindowServices services, string browserDir)
        {
            this.options = options;
            this.services = services;
            this.browserDir = browserDir;
            Text = "Winfy";
            Icon = Icon.ExtractAssociatedIcon(AppPaths.Program);
            BackColor = Color.FromArgb(18, 9, 36);
            var screen = Screen.PrimaryScreen.WorkingArea;
            ClientSize = options.Size.IsEmpty
                ? new Size(Math.Min(1500, screen.Width - 40), Math.Min(920, screen.Height - 60))
                : options.Size;
            MinimumSize = new Size(680, 560);
            StartPosition = FormStartPosition.CenterScreen;
            web.DefaultBackgroundColor = BackColor;
            Controls.Add(web);
            Load += OnLoad;
            FormClosing += (s, e) =>
            {
                if (busy)
                    e.Cancel = true;
            };
            Resize += (s, e) => SaveMemory(WindowState == FormWindowState.Minimized);
        }

        async void OnLoad(object sender, EventArgs e)
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4); // barra de título escura
                var env = await CoreWebView2Environment.CreateAsync(null, browserDir, new CoreWebView2EnvironmentOptions(BrowserOptions));
                await web.EnsureCoreWebView2Async(env);
                web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                web.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    Host,
                    Path.Combine(AppPaths.Folder, "ui"),
                    CoreWebView2HostResourceAccessKind.Deny
                );
                web.CoreWebView2.WebMessageReceived += OnMessage;
                web.CoreWebView2.Navigate("https://" + Host + "/index.html" + options.Hash);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        /// <summary>Minimizado, a página devolve a memória que conseguir; ao voltar, retoma o ritmo normal.</summary>
        void SaveMemory(bool on)
        {
            if (web.CoreWebView2 != null)
                web.CoreWebView2.MemoryUsageTargetLevel = on
                    ? CoreWebView2MemoryUsageTargetLevel.Low
                    : CoreWebView2MemoryUsageTargetLevel.Normal;
        }

        async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var msg = json.Deserialize<Dictionary<string, object>>(e.TryGetWebMessageAsString());
                switch ((string)msg["type"])
                {
                    case "home":
                        SendHome();
                        break;
                    case "catalog":
                        await SendCatalog();
                        break;
                    case "save":
                        services.Configs.Write(ConfigStore.Pointer, (string)msg["config"]);
                        break;
                    case "theme.save":
                        services.Configs.Write(ConfigStore.Windows, (string)msg["config"]);
                        break;
                    case "restore":
                        services.Cursors.Restore();
                        Reply("restored", null);
                        break;
                    case "theme.restore":
                        await Busy(services.Theme.Restore);
                        Reply("restored", null);
                        break;
                    case "apply":
                        ApplyCursors(msg);
                        break;
                    case "theme.apply":
                        await ApplyTheme(msg);
                        msg = null;
                        FreeMemory();
                        break;
                    case "shot":
                        await SaveShot();
                        break;
                    case "error":
                        throw new InvalidOperationException((string)msg["text"]);
                }
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        void SendHome()
        {
            services.Steps.Mark("tela pronta");
            Reply(
                "state",
                new
                {
                    cursor = services.Configs.Read(ConfigStore.Pointer),
                    theme = services.Configs.Read(ConfigStore.Windows),
                    applied = services.Theme.Applied,
                    cursorApplied = services.Cursors.Applied,
                    admin = services.Admin,
                }
            );
        }

        async Task SendCatalog()
        {
            await StaTask.Run(() => catalog = services.Computer.ReadCatalog());
            services.Steps.Mark("programas lidos");
            Reply(
                "catalog",
                new
                {
                    iconKeys = services.Theme.StoredIcons.Keys,
                    catalog.logos,
                    desktop = services.Computer.ReadDesktop(catalog),
                    apps = catalog.apps.Select(a => new
                    {
                        a.id,
                        a.name,
                        a.icon,
                    }),
                    types = catalog.types,
                }
            );
            foreach (var a in catalog.apps)
                a.icon = null; // a página já recebeu as imagens
            catalog.logos.Clear();
            FreeMemory();
        }

        void ApplyCursors(Dictionary<string, object> msg)
        {
            services.Steps.Mark("ponteiro desenhado");
            services.Cursors.Apply(CursorReader.Read((IEnumerable)msg["cursors"]), Convert.ToInt32(msg["size"]));
            services.Steps.Mark("ponteiro aplicado");
            services.Steps.Save();
            Done(0);
        }

        async Task ApplyTheme(Dictionary<string, object> msg)
        {
            services.Steps.Mark("desenhos prontos");
            var request = ThemeRequestReader.Read(msg, catalog, services.Theme.StoredIcons);
            await Busy(() => services.Theme.Apply(request));
            services.Steps.Mark("fim");
            services.Steps.Save();
            Done(services.Theme.Failed.Count);
        }

        // As mensagens com imagens passam de 10 MB cada, e o .NET demora a devolver blocos desse tamanho.
        static void FreeMemory()
        {
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
        }

        async Task Busy(Action work)
        {
            busy = true;
            try
            {
                await StaTask.Run(work);
            }
            finally
            {
                busy = false;
            }
        }

        void Done(int failed)
        {
            if (options.Apply)
                Close();
            else
                Reply("applied", new { failed = failed, iconKeys = services.Theme.StoredIcons.Keys });
        }

        async Task SaveShot()
        {
            if (options.ShotFile == null)
                return;
            using (var png = File.Create(options.ShotFile))
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, png);
            Close();
        }

        void Reply(string type, object config)
        {
            web.CoreWebView2.PostWebMessageAsString(
                json.Serialize(
                    new
                    {
                        type = type,
                        config = config,
                        auto = options.Apply,
                        shot = options.ShotFile != null,
                    }
                )
            );
        }

        void Fail(Exception ex)
        {
            services.Log(ex);
            ExitCode = 1;
            if (options.Automatic)
            {
                Close();
                return;
            }
            if (web.CoreWebView2 != null)
                Reply("failed", ex.Message);
            else
                MessageBox.Show(ex.Message, "Winfy");
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
