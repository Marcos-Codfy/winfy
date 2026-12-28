using System;
using System.Runtime.InteropServices;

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

    /// <summary>Avisa quando a saída de som padrão troca, como ao ligar ou desligar um fone Bluetooth.</summary>
    sealed class DefaultOutputWatch : IDeviceCallback, IDisposable
    {
        const int Multimedia = 1;
        readonly AudioDevices.IEnumerator devices;
        readonly Action changed;

        public DefaultOutputWatch(AudioDevices.IEnumerator devices, Action changed)
        {
            this.devices = devices;
            this.changed = changed;
            devices.RegisterEndpointNotificationCallback(this);
        }

        // O Windows avisa uma vez por papel (sistema, multimídia e chamadas); o volume segue o de multimídia.
        int IDeviceCallback.OnDefaultDeviceChanged(int flow, int role, string id)
        {
            if (flow == AudioDevices.Playback && role == Multimedia)
                changed();
            return 0;
        }

        int IDeviceCallback.OnDeviceStateChanged(string id, int state)
        {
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
