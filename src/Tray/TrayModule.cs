using System;
using System.IO;
using Winfy.Desktop.Infrastructure;
using Winfy.Tray.Application;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;

namespace Winfy.Tray
{
    /// <summary>Monta a bandeja com os aparelhos do Windows.</summary>
    static class TrayModule
    {
        public static string File(string dataDir)
        {
            return Path.Combine(dataDir, "bandeja.txt");
        }

        public static TrayPresenter Create(string dataDir, Action<Exception> onError, Action<Exception> onBroken)
        {
            var look = TrayLookFile.Read(System.IO.File.ReadAllText(File(dataDir)));
            var runner = new Runner(onError, "bandeja");
            var player = new Runner(onError, "musica");
            var power = new BluetoothNodes();
            var hidden = new WindowsHiddenIcons();
            var sound = new DefaultVolume(new CoreAudioOutputs());
            var devices = new TrayDevices
            {
                Volume = sound,
                Brightness = new WmiBrightness(),
                Battery = new WindowsBattery(),
                Network = new WindowsNetwork(),
                Radios = new WindowsRadios(),
                Keyboard = new WindowsKeyboard(),
                Media = new WindowsMedia(),
                MediaKeys = new MediaKeyboard(),
                Power = power,
                Projection = new WindowsProjection(),
                Shell = new WindowsShell(),
                Hidden = hidden,
                EnergySaver = new WindowsEnergySaver(),
                NightLight = new WindowsNightLight(),
            };
            var wifi = new WindowsWifi();
            var lists = new TrayLists
            {
                Wifi = new WifiService(wifi, runner),
                Gadgets = new GadgetService(new WindowsGadgets(), power, runner),
                Sound = new SoundService(new WindowsOutputs(), new WindowsAppSounds(), runner),
            };
            return new TrayPresenter(
                look,
                new TrayService(devices, runner, player),
                new HiddenService(hidden, new HiddenIconFile(Path.Combine(dataDir, "ocultos.bin")), runner),
                lists,
                new TrayDesk
                {
                    Reader = new ScreenReader(),
                    Motion = new WindowsMotion(),
                    Front = new FrontWatch(),
                },
                runner,
                onBroken,
                runner,
                player,
                wifi,
                hidden,
                sound
            );
        }
    }
}
