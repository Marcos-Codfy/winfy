using System;
using Winfy.Common;
using Winfy.Notice.Presentation;
using Winfy.Startup.Domain;

namespace Winfy.Notice
{
    /// <summary>Liga e desliga o aviso de vidro conforme o arquivo de aparência. Se falhar, o aviso do Windows volta.</summary>
    sealed class NoticeHost : IDisposable
    {
        readonly string dataDir,
            file;
        readonly WatchedFolder folder;
        readonly Action<Exception> log;
        DateTime loaded;
        NoticePresenter shown;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public NoticeHost(string dataDir, WatchedFolder folder, Action<Exception> log)
        {
            this.folder = folder;
            this.dataDir = dataDir;
            file = NoticeModule.File(dataDir);
            this.log = log;
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Refresh()
        {
            var time = folder.Written(file);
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
                shown = NoticeModule.Create(dataDir, log, Fail);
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
