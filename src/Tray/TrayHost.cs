using System;
using System.Drawing;
using System.IO;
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
        readonly Action<Exception> log;
        TrayPresenter tray;
        DateTime loaded;
        int clearAt;
        bool cleared;
        int polled;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public TrayHost(string dataDir, Action<Exception> log)
        {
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
            var time = islands && File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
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

        /// <param name="area">Lugar da bandeja original na tela; vazio enquanto ele não é conhecido.</param>
        public void Place(Rectangle area, bool visible, int now)
        {
            if (tray == null)
                return;
            if (area.IsEmpty || !visible)
                cleared = false;
            else if (!cleared)
            {
                cleared = true;
                clearAt = now + Wait;
            }
            Try(() => tray.Place(area, cleared && now - clearAt >= 0));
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
            cleared = false;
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
