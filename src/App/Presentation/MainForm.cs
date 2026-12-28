using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Winfy.Common;

namespace Winfy.App.Presentation
{
    /// <summary>Janela única: mostra as páginas e leva os pedidos delas a quem atende.</summary>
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
        readonly PageRequests requests;
        readonly string browserDir;
        public int ExitCode { get; private set; }

        public MainForm(WindowOptions options, WindowServices services, string browserDir)
        {
            this.options = options;
            this.services = services;
            this.browserDir = browserDir;
            requests = new PageRequests(services, Reply, SaveShot, options.Apply ? Close : (Action)null);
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
                if (requests.Busy)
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
                // Sem guardar a mensagem aqui: com imagens ela passa de 10 MB, e quem atende a solta assim que termina.
                await requests.Answer(json.Deserialize<Dictionary<string, object>>(e.TryGetWebMessageAsString()));
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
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
