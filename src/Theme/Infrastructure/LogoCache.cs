using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Winfy.Common;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>
    /// Guarda em disco os logos já lidos, porque extrair cada um do programa é a parte lenta de abrir o Winfy.
    /// Um logo é lido de novo quando o arquivo muda ou, nos apps da Loja, uma vez por semana.
    /// </summary>
    sealed class LogoCache
    {
        const int Size = 128;
        readonly string file;
        readonly Dictionary<string, string> old = new Dictionary<string, string>();
        readonly ConcurrentDictionary<string, string> used = new ConcurrentDictionary<string, string>();
        bool changed;

        public LogoCache(string dataDir)
        {
            file = Path.Combine(dataDir, "logos.json");
            try
            {
                if (File.Exists(file))
                    old = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, string>>(
                        File.ReadAllText(file)
                    ) ?? old;
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is ArgumentException || ex is InvalidOperationException))
                    throw;
            } // arquivo estragado: lê tudo de novo
        }

        /// <param name="source">Arquivo ou "shell:AppsFolder\ID".</param>
        /// <param name="target">Programa para onde o atalho aponta, se houver: uma atualização dele também conta.</param>
        public byte[] Png(string source, string target)
        {
            string key =
                    Identity(source)
                    + "|"
                    + Size
                    + "|"
                    + (source.StartsWith("shell:") ? (DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay / 7).ToString() : Stamp(target)),
                text;
            if (used.TryGetValue(key, out text) || old.TryGetValue(key, out text))
            {
                used[key] = text;
                return text == "" ? null : Convert.FromBase64String(text);
            }
            ItemImage.Png(source, Size); // a primeira leitura às vezes vem em baixa resolução; a segunda já vem certa
            var png = ItemImage.Png(source, Size);
            used[key] = png == null ? "" : Convert.ToBase64String(png);
            changed = true;
            return png;
        }

        // Atalho: vale o conteúdo, porque o original ora está no lugar dele, ora na cópia de segurança.
        static string Identity(string source)
        {
            string ext = Path.GetExtension(source).ToLowerInvariant();
            if (source.StartsWith("shell:") || !File.Exists(source))
                return source;
            return ext == ".lnk" || ext == ".url" ? "atalho " + ContentHash.Of(File.ReadAllBytes(source)) : source + "|" + Stamp(source);
        }

        static string Stamp(string path)
        {
            return !string.IsNullOrEmpty(path) && File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks.ToString() : "";
        }

        public void Save()
        {
            if (!changed && used.Count == old.Count)
                return;
            try
            {
                File.WriteAllText(
                    file,
                    new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(used.ToDictionary(p => p.Key, p => p.Value))
                );
            }
            catch (IOException) { }
        }
    }
}
