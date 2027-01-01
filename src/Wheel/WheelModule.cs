using System;
using System.IO;
using Winfy.Common;
using Winfy.Desktop.Infrastructure;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;
using Winfy.Wheel.Infrastructure;
using Winfy.Wheel.Presentation;

namespace Winfy.Wheel
{
    /// <summary>Monta as roletas com os conversores e as ferramentas do Windows.</summary>
    static class WheelModule
    {
        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "roletas.txt");
        }

        public static WheelPresenter Create(string dataDir, Action<Exception> onError, Action<Exception> onBroken)
        {
            string text = System.IO.File.ReadAllText(File(dataDir));
            var options = WheelOptions.Read(text);
            var run = new Runner(onError, "roletas");
            var screen = new ScreenReader();
            var pointer = new WindowsPointer();
            var picker = new ScreenPicker(screen);
            var clipboard = new WindowsClipboard();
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
            var desk = new WheelDesk
            {
                Reader = screen,
                Motion = new WindowsMotion(),
                Places = new WindowsPlaces(),
                Pointer = pointer,
                Focus = new WindowsFocus(),
                Shortcuts = new Shortcuts(options, pointer),
                Accept = window => new FileDrop(window),
            };
            return new WheelPresenter(options, new PaintKit(TrayLookFile.Read(text)), run, converts, tools, desk, onBroken, picker, run);
        }
    }
}
