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

    /// <summary>
    /// Volume da saída de som padrão. O Windows avisa quando ele muda por outro caminho, como as teclas do teclado.
    /// Esse aviso vale só para uma saída: quando um fone entra ou sai, a inscrição passa para a saída nova.
    /// </summary>
    sealed class CoreAudioVolume : IVolume, IAudioCallback, IDisposable
    {
        readonly AudioDevices.IEnumerator devices = (AudioDevices.IEnumerator)AudioDevices.Maker();
        readonly DefaultOutputWatch watch;
        readonly object gate = new object();
        IEndpoint endpoint;
        string id;
        bool closed;

        public event Action Changed = delegate { };

        public CoreAudioVolume()
        {
            // Quem recebe o aviso lê o volume, e é essa leitura que faz a inscrição na saída nova.
            watch = new DefaultOutputWatch(devices, () => Changed());
        }

        IEndpoint Current()
        {
            lock (gate)
            {
                AudioDevices.IDevice device;
                if (closed)
                    return null;
                if (devices.GetDefaultAudioEndpoint(AudioDevices.Playback, 1, out device) != 0)
                {
                    Leave();
                    return null;
                }
                string now = AudioDevices.Id(device);
                if (now == id && endpoint != null)
                    return endpoint;
                var next = AudioDevices.Service<IEndpoint>(device);
                if (next == null)
                    return null;
                Leave();
                endpoint = next;
                id = now;
                endpoint.RegisterControlChangeNotify(this);
                return endpoint;
            }
        }

        void Leave()
        {
            if (endpoint != null)
                endpoint.UnregisterControlChangeNotify(this);
            endpoint = null;
            id = null;
        }

        public double Level
        {
            get
            {
                var e = Current();
                float v;
                return e != null && e.GetMasterVolumeLevelScalar(out v) == 0 ? v : -1;
            }
            set
            {
                var e = Current();
                var none = Guid.Empty;
                if (e != null)
                    e.SetMasterVolumeLevelScalar((float)value, ref none);
            }
        }
        public bool Muted
        {
            get
            {
                var e = Current();
                bool m;
                return e != null && e.GetMute(out m) == 0 && m;
            }
            set
            {
                var e = Current();
                var none = Guid.Empty;
                if (e != null)
                    e.SetMute(value, ref none);
            }
        }

        int IAudioCallback.OnNotify(IntPtr data)
        {
            Changed();
            return 0;
        }

        public void Dispose()
        {
            watch.Dispose();
            lock (gate)
            {
                closed = true;
                Leave();
            }
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEndpoint
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IAudioCallback callback);

            [PreserveSig]
            int UnregisterControlChangeNotify(IAudioCallback callback);

            [PreserveSig]
            int GetChannelCount(out int count);

            [PreserveSig]
            int SetMasterVolumeLevel(float db, ref Guid context);

            [PreserveSig]
            int SetMasterVolumeLevelScalar(float level, ref Guid context);

            [PreserveSig]
            int GetMasterVolumeLevel(out float db);

            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float level);

            [PreserveSig]
            int SetChannelVolumeLevel(int channel, float db, ref Guid context);

            [PreserveSig]
            int SetChannelVolumeLevelScalar(int channel, float level, ref Guid context);

            [PreserveSig]
            int GetChannelVolumeLevel(int channel, out float db);

            [PreserveSig]
            int GetChannelVolumeLevelScalar(int channel, out float level);

            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);

            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
    }
}
