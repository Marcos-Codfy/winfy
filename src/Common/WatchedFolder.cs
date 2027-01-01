using System;
using System.Collections.Generic;
using System.IO;

namespace Winfy.Common
{
    /// <summary>
    /// Quando cada arquivo de uma pasta foi gravado. Só vai ao disco depois que o Windows avisa que algo mudou nela; por
    /// garantia, também confere de tempos em tempos, caso um aviso se perca.
    /// </summary>
    sealed class WatchedFolder : IDisposable
    {
        readonly int lasting;
        readonly Dictionary<string, DateTime> known = new Dictionary<string, DateTime>();
        readonly FileSystemWatcher watcher;
        int checkedAt;
        volatile bool stale = true;

        /// <param name="lasting">Por quantos milissegundos uma leitura vale sem nenhum aviso.</param>
        public WatchedFolder(string folder, int lasting = 5000)
        {
            this.lasting = lasting;
            Directory.CreateDirectory(folder);
            watcher = new FileSystemWatcher(folder)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            };
            FileSystemEventHandler seen = (sender, e) => stale = true;
            watcher.Created += seen;
            watcher.Changed += seen;
            watcher.Deleted += seen;
            watcher.Renamed += (sender, e) => stale = true;
            watcher.Error += (sender, e) => stale = true;
            watcher.EnableRaisingEvents = true;
        }

        /// <summary>Data de gravação, ou DateTime.MinValue quando o arquivo não existe. Use sempre na mesma linha de execução.</summary>
        public DateTime Written(string file)
        {
            int now = Environment.TickCount;
            if (stale || now - checkedAt >= lasting)
            {
                stale = false; // antes de ler: um aviso que chegue durante a leitura continua valendo
                checkedAt = now;
                known.Clear();
            }
            DateTime time;
            if (!known.TryGetValue(file, out time))
                known[file] = time = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
            return time;
        }

        public bool Has(string file)
        {
            return Written(file) != DateTime.MinValue;
        }

        public void Dispose()
        {
            watcher.Dispose();
        }
    }
}
