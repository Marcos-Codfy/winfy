using System;
using System.Runtime.InteropServices;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Controle de volume de uma saída (IAudioEndpointVolume). A ordem dos métodos é a da interface do Windows.</summary>
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEndpointVolume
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
