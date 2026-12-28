using System;
using Winfy.Startup.Domain;
using Winfy.Wheel.Presentation;

namespace Winfy.Wheel
{
    /// <summary>Liga e desliga as roletas conforme o arquivo gravado pelo Winfy. Se falharem, saem de cena sem afetar a barra.</summary>
    sealed class WheelHost : IDisposable
    {
        readonly string dataDir,
            file;
        readonly Action<Exception> log;
        DateTime loaded;
        WheelPresenter shown;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public WheelHost(string dataDir, Action<Exception> log)
        {
            this.dataDir = dataDir;
            file = WheelModule.File(dataDir);
            this.log = log;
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
                shown = WheelModule.Create(dataDir, log, Fail);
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
