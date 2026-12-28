using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Winfy.Taskbar.Application;

namespace Winfy.Startup.Infrastructure
{
    /// <summary>Anota em inicio.txt quando cada parte da barra ficou pronta na última abertura, para medir a demora de verdade.</summary>
    sealed class StartClock : IStartClock
    {
        readonly string file;
        readonly List<string> lines = new List<string>();
        readonly HashSet<string> seen = new HashSet<string>();
        readonly DateTime born = Process.GetCurrentProcess().StartTime;

        public StartClock(string dataDir)
        {
            file = Path.Combine(dataDir, "inicio.txt");
            lines.Add("processo aberto em " + born.ToString("dd/MM/yyyy HH:mm:ss.fff"));
        }

        public void Mark(string step)
        {
            if (seen.Add(step))
                lines.Add(string.Format("{0,6} ms  {1}", (long)(DateTime.Now - born).TotalMilliseconds, step));
        }

        public void Save()
        {
            try
            {
                File.WriteAllLines(file, lines);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        } // só um registro
    }
}
