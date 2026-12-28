using System;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Avisos do Windows sobre os aparelhos de som. A ordem dos métodos é a da interface do Windows.</summary>
    [ComVisible(true), Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDeviceCallback
    {
        [PreserveSig]
        int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);

        [PreserveSig]
        int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);

        [PreserveSig]
        int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);

        [PreserveSig]
        int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string id);

        [PreserveSig]
        int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, AudioDevices.Key key);
    }

    /// <summary>Saídas de som do Windows. Avisa quando a padrão troca ou muda de estado, como ao ligar um fone Bluetooth.</summary>
    sealed class CoreAudioOutputs : ISoundOutputs, IDeviceCallback
    {
        const int Multimedia = 1;
        readonly AudioDevices.IEnumerator devices = (AudioDevices.IEnumerator)AudioDevices.Maker();

        public event Action Changed = delegate { };

        public CoreAudioOutputs()
        {
            devices.RegisterEndpointNotificationCallback(this);
        }

        public string Default
        {
            get
            {
                AudioDevices.IDevice device;
                return devices.GetDefaultAudioEndpoint(AudioDevices.Playback, Multimedia, out device) == 0 ? AudioDevices.Id(device) : "";
            }
        }

        public ISoundOutput Open(string id)
        {
            return CoreAudioOutput.Open(id);
        }

        // O Windows avisa uma vez por papel (sistema, multimídia e chamadas); o volume segue o de multimídia.
        int IDeviceCallback.OnDefaultDeviceChanged(int flow, int role, string id)
        {
            if (flow == AudioDevices.Playback && role == Multimedia)
                Changed();
            return 0;
        }

        int IDeviceCallback.OnDeviceStateChanged(string id, int state)
        {
            Changed();
            return 0;
        }

        int IDeviceCallback.OnDeviceAdded(string id)
        {
            return 0;
        }

        int IDeviceCallback.OnDeviceRemoved(string id)
        {
            return 0;
        }

        int IDeviceCallback.OnPropertyValueChanged(string id, AudioDevices.Key key)
        {
            return 0;
        }

        public void Dispose()
        {
            devices.UnregisterEndpointNotificationCallback(this);
        }
    }
}
