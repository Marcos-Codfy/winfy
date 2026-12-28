using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Acha o FFmpeg: primeiro na pasta do Winfy, depois no que estiver instalado no Windows.</summary>
    static class FfmpegFinder
    {
        const string Name = "ffmpeg.exe";
        public const string Missing = "Falta instalar o FFmpeg. Veja o LEIA-ME do Winfy.";

        /// <param name="own">Pasta do Winfy reservada para ele.</param>
        /// <returns>Nulo se não estiver instalado.</returns>
        public static string Find(string own)
        {
            string links = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\WinGet\Links"
            );
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            return In(new[] { own, links }.Concat(path.Split(';')));
        }

        public static string In(IEnumerable<string> folders)
        {
            return folders
                .Select(f => f.Trim().Trim('"'))
                .Where(f => f != "" && f.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                .Select(f => Path.Combine(f, Name))
                .FirstOrDefault(File.Exists);
        }
    }
}
