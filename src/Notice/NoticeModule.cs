using System;
using System.IO;
using Winfy.Desktop.Infrastructure;
using Winfy.Notice.Application;
using Winfy.Notice.Infrastructure;
using Winfy.Notice.Presentation;
using Winfy.Tray.Application;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Notice
{
    /// <summary>Monta o aviso de volume e brilho com os aparelhos do Windows.</summary>
    static class NoticeModule
    {
        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "avisos.txt");
        }

        public static NoticePresenter Create(string dataDir, Action<Exception> onError, Action<Exception> onBroken)
        {
            var look = TrayLookFile.Read(System.IO.File.ReadAllText(File(dataDir)));
            var run = new Runner(onError, "avisos");
            var sound = new DefaultVolume(new CoreAudioOutputs());
            var lights = new WmiBrightnessEvents();
            var native = new WindowsNotice();
            return new NoticePresenter(
                new PaintKit(look),
                new GlassMaker(new ScreenReader(), look),
                new NoticeService(sound, new WmiBrightness(), lights, native, new VolumeKeys(), run),
                native,
                new WindowsPlaces(),
                new WindowsMotion(),
                run,
                onBroken,
                native,
                lights,
                sound,
                run
            );
        }
    }
}
