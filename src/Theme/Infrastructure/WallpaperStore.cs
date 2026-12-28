using System;
using System.IO;
using System.Linq;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Papéis de parede que vêm prontos com o Winfy. O Windows recebe uma cópia, que continua valendo se a pasta do Winfy mudar de lugar.</summary>
    sealed class WallpaperStore
    {
        const string Prefix = "fundo-";
        readonly string source,
            dir;

        public WallpaperStore(string source, string dir)
        {
            this.source = source;
            this.dir = dir;
        }

        /// <returns>Cópia do fundo, marcada como a última usada.</returns>
        public string Keep(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Any(c => !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-'))
                throw new ArgumentException("Nome de fundo inválido: " + key);
            string file = Path.Combine(dir, Prefix + key + ".png");
            if (!File.Exists(file))
            {
                Directory.CreateDirectory(dir);
                File.Copy(Path.Combine(source, key + ".png"), file + ".novo", true); // só ganha o nome final depois de inteiro
                File.Move(file + ".novo", file);
            }
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
            return file;
        }

        public void Trim(int keep)
        {
            if (!Directory.Exists(dir))
                return;
            foreach (string f in Directory.GetFiles(dir, Prefix + "*.png").OrderByDescending(File.GetLastWriteTimeUtc).Skip(keep))
                File.Delete(f);
        }
    }
}
