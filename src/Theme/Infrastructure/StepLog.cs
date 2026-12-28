using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Winfy.Theme.Application;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Anota quanto cada etapa da última aplicação levou, em tempos.txt, para achar o que ficou lento.</summary>
    sealed class StepLog : IStepLog
    {
        readonly StringBuilder text = new StringBuilder();
        readonly object gate = new object();
        long last;
        readonly string file;

        public StepLog(string dataDir)
        {
            file = Path.Combine(dataDir, "tempos.txt");
        }

        static long Now
        {
            get { return (long)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds; }
        }

        public void Mark(string step)
        {
            lock (gate)
            {
                long now = Now;
                text.AppendLine(string.Format("{0,7} ms  +{1,6}  {2}", now, now - last, step));
                last = now;
            }
        }

        public void Save()
        {
            lock (gate)
            {
                try
                {
                    File.WriteAllText(file, text.ToString());
                }
                catch (IOException) { } // só um registro: não pode atrapalhar a aplicação
                text.Clear();
            }
        }
    }
}
