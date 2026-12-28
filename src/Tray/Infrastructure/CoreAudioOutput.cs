using System;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    [ComVisible(true), Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioCallback
    {
        [PreserveSig]
        int OnNotify(IntPtr data);
    }

    /// <summary>Volume de uma saída de som. O Windows avisa quando ele muda por outro caminho, como as teclas do teclado.</summary>
    sealed class CoreAudioOutput : ISoundOutput, IAudioCallback
    {
        readonly IEndpointVolume volume;
        Action changed;

        public string Id { get; private set; }

        CoreAudioOutput(string id, IEndpointVolume volume)
        {
            Id = id;
            this.volume = volume;
        }

        /// <summary>Nulo se a saída ainda não oferece o controle de volume.</summary>
        public static CoreAudioOutput Open(string id)
        {
            var device = AudioDevices.Find(id);
            var volume = device == null ? null : AudioDevices.Service<IEndpointVolume>(device);
            return volume == null ? null : new CoreAudioOutput(id, volume);
        }

        public bool Listen(Action happened)
        {
            if (changed != null)
                return true;
            changed = happened;
            if (volume.RegisterControlChangeNotify(this) != 0)
                changed = null;
            return changed != null;
        }

        public bool Read(out double level, out bool muted)
        {
            float v;
            muted = false;
            bool ok = volume.GetMasterVolumeLevelScalar(out v) == 0 && volume.GetMute(out muted) == 0;
            level = v;
            return ok;
        }

        public bool Write(double level)
        {
            var none = Guid.Empty;
            return volume.SetMasterVolumeLevelScalar((float)level, ref none) >= 0;
        }

        public bool Mute(bool on)
        {
            var none = Guid.Empty;
            return volume.SetMute(on, ref none) >= 0; // 1 quer dizer que já estava assim
        }

        int IAudioCallback.OnNotify(IntPtr data)
        {
            var tell = changed;
            if (tell != null)
                tell();
            return 0;
        }

        public void Dispose()
        {
            if (changed != null)
                volume.UnregisterControlChangeNotify(this);
            changed = null;
        }
    }
}
