using System;
using System.Collections.Generic;
using System.IO;
using Winfy.Bar.Application;
using Winfy.Bar.Infrastructure;
using Winfy.Bar.Presentation;
using Winfy.Common;
using Winfy.Desktop.Application;
using Winfy.Desktop.Infrastructure;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Bar
{
    /// <summary>
    /// Liga e desliga a camada viva de cada barra de tarefas: vidro igual ao da bandeja, ou só os ícones com a cor cheia
    /// quando a barra é transparente. Se falhar, a barra fica como o Windows a desenha até a aparência ser aplicada de novo.
    /// </summary>
    sealed class BarGlassHost : IDisposable
    {
        readonly string file;
        readonly WatchedFolder folder;
        readonly Action<Exception> log;
        readonly IScreenReader reader = new ScreenReader();
        readonly IBackdrop scenery = new Backdrop();
        readonly IPointer mouse = new WindowsPointer();
        readonly Dictionary<IntPtr, AppsWindow> windows = new Dictionary<IntPtr, AppsWindow>();
        string mode = "";
        bool glass,
            on,
            broken;
        PaintKit kit;

        public BarGlassHost(string dataDir, WatchedFolder folder, Action<Exception> log)
        {
            this.folder = folder;
            file = File(dataDir);
            this.log = log;
        }

        public bool On
        {
            get { return on && !broken; }
        }

        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "vidro.txt");
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Refresh(bool islands, byte alpha)
        {
            bool look = islands && folder.Has(file);
            string now =
                look ? "vidro " + folder.Written(file).Ticks
                : alpha < 255 ? "ícones"
                : "";
            if (now == mode)
            {
                BackgroundChanged();
                return;
            }
            Clear();
            mode = now;
            glass = look;
            broken = false;
            on = now != "";
            if (on)
                Try(() => kit = new PaintKit(look ? TrayLookFile.Read(System.IO.File.ReadAllText(file)) : new TrayLook()));
        }

        /// <summary>Camada de uma barra, ou nulo quando ela fica como o Windows a desenha.</summary>
        public AppsWindow Of(IntPtr bar)
        {
            AppsWindow w;
            if (!on || broken || kit == null)
                return null;
            if (windows.TryGetValue(bar, out w))
                return w;
            try
            {
                return windows[bar] = new AppsWindow(bar, kit, glass, scenery, mouse, ready => new BarCamera(bar, reader, ready, log));
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return null;
            } // com o menu Iniciar aberto o Windows recusa: tenta na próxima vez
        }

        public void Drop(IntPtr bar)
        {
            AppsWindow w;
            if (windows.TryGetValue(bar, out w))
            {
                windows.Remove(bar);
                w.Dispose();
            }
        }

        public void BackgroundChanged()
        {
            foreach (var w in windows.Values)
                w.BackgroundChanged();
        }

        public void Try(Action work)
        {
            if (broken)
                return;
            try
            {
                work();
            }
            catch (Exception ex)
            {
                broken = true;
                log(ex);
                Clear();
            }
        }

        void Clear()
        {
            foreach (var w in windows.Values)
                w.Dispose();
            windows.Clear();
            if (kit != null)
                kit.Dispose();
            kit = null;
            mode = "";
        }

        public void Dispose()
        {
            Clear();
            on = false;
        }
    }
}
