using System;
using System.IO;
using Winfy.Notice.Presentation;
using Winfy.Startup.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Notice
{
    /// <summary>Liga e desliga o aviso de vidro conforme o arquivo de aparência. Se falhar, o aviso do Windows volta.</summary>
    sealed class NoticeHost : IDisposable
    {
        readonly string file;
        readonly Action<Exception> log;
        DateTime loaded;
        NoticePresenter shown;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public NoticeHost(string dataDir, Action<Exception> log)
        {
            file = File(dataDir);
            this.log = log;
        }

        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "avisos.txt");
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Refresh()
        {
            var time = System.IO.File.Exists(file) ? System.IO.File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
            if (time == loaded && !retry.Due(Environment.TickCount))
            {
                if (shown != null)
                    shown.Second();
                return;
            }
            loaded = time;
            Close();
            if (time == DateTime.MinValue)
                return;
            try
            {
                shown = new NoticePresenter(TrayLookFile.Read(System.IO.File.ReadAllText(file)), log, Fail);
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
            var old = shown;
            shown = null;
            if (old != null)
                old.Dispose();
        }

        public void Dispose()
        {
            Close();
        }
    }
}
