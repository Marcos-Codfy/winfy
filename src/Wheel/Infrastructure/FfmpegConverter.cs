using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Vídeo, áudio e imagem pelo FFmpeg. Ele só existe na memória durante a conversão.</summary>
    sealed class FfmpegConverter : IConverter
    {
        readonly Func<string> find;

        /// <param name="find">Onde está o ffmpeg.exe, ou nulo. É perguntado a cada conversão: ele pode ser instalado com o Winfy aberto.</param>
        public FfmpegConverter(Func<string> find)
        {
            this.find = find;
        }

        public bool Handles(FileKind kind, string format)
        {
            return (kind == FileKind.Video || kind == FileKind.Audio || kind == FileKind.Image || kind == FileKind.Animation)
                && format != "pdf";
        }

        public string[] Convert(string source, string format, string target, Action<double> progress, CancellationToken stop)
        {
            string exe = find();
            if (exe == null)
                throw new FileNotFoundException(FfmpegFinder.Missing);
            // Com nome provisório e oculto: na pasta só aparece o arquivo pronto.
            string temp = Path.Combine(
                    Path.GetDirectoryName(target),
                    "~winfy-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "." + format
                ),
                palette = Path.ChangeExtension(Path.GetTempFileName(), ".png");
            try
            {
                var info = MediaInfo.Parse(Run(exe, "-i " + Quote(source), 0, null, stop, true));
                var passes = FfmpegRecipe.For(format, info, false);
                for (int i = 0; i < passes.Length; i++)
                {
                    bool last = i == passes.Length - 1;
                    int index = i;
                    string line = passes[i].Replace("{palette}", Quote(palette));
                    Run(
                        exe,
                        "-i " + Quote(source) + " " + line + (last ? " " + Quote(temp) : ""),
                        info.Seconds,
                        r => progress((index + r) / passes.Length),
                        stop,
                        false
                    );
                }
                if (!File.Exists(temp) || new FileInfo(temp).Length == 0)
                    throw new InvalidOperationException("O arquivo saiu vazio.");
                stop.ThrowIfCancellationRequested();
                string free = Formats.NewName(source, format, p => File.Exists(p) || Directory.Exists(p)); // outro programa pode ter usado o nome enquanto isso
                File.Move(temp, free);
                return new[] { free };
            }
            finally
            {
                foreach (string f in new[] { temp, palette, Path.ChangeExtension(palette, ".tmp") })
                    try
                    {
                        File.Delete(f);
                    }
                    catch (IOException) { }
            }
        }

        static string Quote(string path)
        {
            return "\"" + path + "\"";
        }

        static string Run(string exe, string arguments, double seconds, Action<double> progress, CancellationToken stop, bool probe)
        {
            var log = new StringBuilder();
            var start = new ProcessStartInfo(exe, "-hide_banner -nostdin -y " + (probe ? "" : "-nostats -progress pipe:1 ") + arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                StandardErrorEncoding = Encoding.UTF8,
            };
            using (var p = new Process { StartInfo = start })
            {
                p.ErrorDataReceived += (s, e) =>
                {
                    if (e.Data != null && log.Length < 60000)
                        log.AppendLine(e.Data);
                };
                p.OutputDataReceived += (s, e) =>
                {
                    long us;
                    if (
                        progress == null
                        || seconds <= 0
                        || e.Data == null
                        || !e.Data.StartsWith("out_time_us=")
                        || !long.TryParse(e.Data.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out us)
                    )
                        return;
                    progress(Math.Min(.99, us / 1e6 / seconds));
                };
                p.Start();
                KillWithUs.Add(p);
                try
                {
                    p.PriorityClass = ProcessPriorityClass.BelowNormal;
                }
                catch (InvalidOperationException) { } // já terminou
                p.BeginErrorReadLine();
                p.BeginOutputReadLine();
                while (!p.WaitForExit(80))
                    if (stop.IsCancellationRequested)
                    {
                        try
                        {
                            p.Kill();
                        }
                        catch (InvalidOperationException) { }
                        p.WaitForExit();
                        stop.ThrowIfCancellationRequested();
                    }
                p.WaitForExit(); // termina de ler as mensagens
                stop.ThrowIfCancellationRequested();
                if (!probe && p.ExitCode != 0)
                    throw new InvalidOperationException(Explain(log.ToString()));
            }
            return log.ToString();
        }

        static string Explain(string log)
        {
            if (log.Contains("No space left"))
                return "Acabou o espaço no disco.";
            if (log.Contains("Permission denied"))
                return "Sem permissão para gravar nesta pasta.";
            if (log.Contains("Invalid data found") || log.Contains("moov atom not found"))
                return "O arquivo parece danificado ou incompleto.";
            return "O FFmpeg recusou: "
                + (
                    log.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l != "" && !l.StartsWith("Conversion failed")) ?? "sem detalhe"
                );
        }
    }
}
