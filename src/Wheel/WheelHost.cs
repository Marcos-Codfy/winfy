using System;
using System.IO;
using Winfy.Common;
using Winfy.Startup.Domain;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;
using Winfy.Wheel.Infrastructure;
using Winfy.Wheel.Presentation;

namespace Winfy.Wheel
{
    /// <summary>Liga e desliga as roletas conforme o arquivo gravado pelo Winfy. Se falharem, saem de cena sem afetar a barra.</summary>
    sealed class WheelHost : IDisposable
    {
        readonly string file;
        readonly Action<Exception> log;
        DateTime loaded;
        WheelPresenter shown;
        readonly StartRetry retry = new StartRetry(Environment.TickCount);

        public WheelHost(string dataDir, Action<Exception> log)
        {
            file = File(dataDir);
            this.log = log;
        }

        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "roletas.txt");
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
                shown = Create(System.IO.File.ReadAllText(file));
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        WheelPresenter Create(string text)
        {
            var options = WheelOptions.Read(text);
            var run = new Runner(log);
            var clipboard = new WindowsClipboard();
            var picker = new ScreenPicker();
            var ffmpeg = new FfmpegConverter(() => FfmpegFinder.Find(Path.Combine(AppPaths.Folder, "ffmpeg")));
            var converts = new ConvertService(
                new IConverter[] { new ImagePdfConverter(ffmpeg), new PdfConverter(), new WordConverter(), ffmpeg },
                new RecycleBin(),
                run
            );
            var tools = new Tool[]
            {
                new TextTool(picker, clipboard, run),
                new ColorTool(picker, clipboard),
                new LinkTool("camera", "Capturar", "Foto de uma área", "ms-screenclip:"),
                new LinkTool("record", "Gravar tela", "Marque a área e grave", "ms-screenclip:?type=recording"),
                new HistoryTool(),
                new PinTool(),
                new AwakeTool(),
                new FocusTool(),
            };
            return new WheelPresenter(
                options,
                new PaintKit(TrayLookFile.Read(text)),
                run,
                converts,
                tools,
                new Shortcuts(options),
                Fail,
                picker,
                run
            );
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
