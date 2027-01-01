using System;
using System.Collections.Generic;
using System.Drawing;
using Winfy.Common;
using Winfy.Startup.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Tray
{
    /// <summary>
    /// Liga e desliga a bandeja de vidro conforme o arquivo de aparência. Se ela falhar, sai de cena e a bandeja
    /// original do Windows reaparece; só tenta de novo quando a aparência for aplicada outra vez.
    /// </summary>
    sealed class TrayHost : IDisposable
    {
        const int Wait = 220; // tempo para a barra se redesenhar sem a bandeja original, antes de ler o fundo
        readonly string dataDir,
            file;
        readonly WatchedFolder folder;
        readonly Action<Exception> log;
        TrayPresenter tray;
        DateTime loaded;
        readonly Dictionary<IntPtr, int> clearAt = new Dictionary<IntPtr, int>(); // barras já sem a parte original, e desde quando vale ler o fundo
        int polled;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public TrayHost(string dataDir, WatchedFolder folder, Action<Exception> log)
        {
            this.folder = folder;
            this.dataDir = dataDir;
            this.log = log;
            file = TrayModule.File(dataDir);
        }

        /// <summary>Verdadeiro quando a bandeja original deve sair do recorte da barra.</summary>
        public bool On
        {
            get { return tray != null; }
        }

        /// <summary>A bandeja de vidro já está na tela.</summary>
        public bool Ready
        {
            get { return tray != null && tray.Visible; }
        }

        /// <summary>Uma vez por segundo, ou mais vezes enquanto a barra está sendo montada.</summary>
        public void Refresh(bool islands)
        {
            var time = islands ? folder.Written(file) : DateTime.MinValue;
            int now = Environment.TickCount;
            if (time != loaded || retry.Due(now))
            {
                loaded = time;
                Close();
                if (time != DateTime.MinValue)
                    Try(() =>
                    {
                        tray = TrayModule.Create(dataDir, log, Fail);
                    });
            }
            if (tray != null && (polled == 0 || now - polled >= 900))
            {
                polled = now;
                Try(tray.Second);
            }
        }

        /// <param name="main">Na barra principal entra a bandeja inteira; nas outras, só o relógio.</param>
        /// <param name="area">Lugar da parte original na tela; vazio enquanto ele não é conhecido.</param>
        public void Place(IntPtr bar, bool main, Rectangle area, Rectangle monitor, bool visible, int now)
        {
            if (tray == null)
                return;
            if (area.IsEmpty || !visible)
                clearAt.Remove(bar);
            else if (!clearAt.ContainsKey(bar))
                clearAt[bar] = now + Wait;
            int from;
            bool ready = clearAt.TryGetValue(bar, out from) && now - from >= 0;
            Try(() =>
            {
                if (main)
                    tray.Place(area, monitor, ready);
                else
                    tray.PlaceClock(bar, area, monitor, ready);
            });
        }

        /// <summary>A barra deixou de existir.</summary>
        public void Drop(IntPtr bar)
        {
            clearAt.Remove(bar);
            if (tray != null)
                Try(() => tray.DropClock(bar));
        }

        void Try(Action work)
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        void Fail(Exception ex)
        {
            log(ex);
            Close();
            retry.Failed(Environment.TickCount);
        }

        void Close()
        {
            var old = tray;
            tray = null;
            clearAt.Clear();
            polled = 0;
            if (old != null)
                old.Dispose();
        }

        public void Dispose()
        {
            Close();
        }
    }
}
