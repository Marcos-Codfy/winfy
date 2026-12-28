using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Funções de Wi-Fi do Windows (wlanapi).</summary>
    static class WlanApi
    {
        public const int Denied = 5;

        /// <summary>Nome de rede: tamanho e, em seguida, até 32 bytes.</summary>
        public static string Name(IntPtr at)
        {
            var raw = new byte[Math.Min(32, Marshal.ReadInt32(at))];
            Marshal.Copy(at + 4, raw, 0, raw.Length);
            return Encoding.UTF8.GetString(raw).TrimEnd('\0');
        }

        public delegate void Notice(IntPtr data, IntPtr context);

        [StructLayout(LayoutKind.Sequential)]
        public struct Connection
        {
            public int Mode;
            public IntPtr Profile,
                Ssid,
                Bssids;
            public int Bss,
                Flags;
        }

        [DllImport("wlanapi.dll")]
        public static extern int WlanOpenHandle(int client, IntPtr reserved, out int version, out IntPtr handle);

        [DllImport("wlanapi.dll")]
        public static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        public static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll")]
        public static extern int WlanGetAvailableNetworkList(IntPtr handle, ref Guid card, int flags, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll")]
        public static extern int WlanGetNetworkBssList(
            IntPtr handle,
            ref Guid card,
            IntPtr name,
            int kind,
            bool secure,
            IntPtr reserved,
            out IntPtr list
        );

        [DllImport("wlanapi.dll")]
        public static extern int WlanScan(IntPtr handle, ref Guid card, IntPtr name, IntPtr data, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        public static extern int WlanConnect(IntPtr handle, ref Guid card, ref Connection how, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        public static extern int WlanDisconnect(IntPtr handle, ref Guid card, IntPtr reserved);

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        public static extern int WlanSetProfile(
            IntPtr handle,
            ref Guid card,
            int flags,
            string xml,
            string security,
            bool overwrite,
            IntPtr reserved,
            out int reason
        );

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        public static extern int WlanDeleteProfile(IntPtr handle, ref Guid card, string name, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        public static extern int WlanRegisterNotification(
            IntPtr handle,
            int source,
            bool ignoreRepeated,
            Notice callback,
            IntPtr context,
            IntPtr reserved,
            out int before
        );

        [DllImport("wlanapi.dll")]
        public static extern void WlanFreeMemory(IntPtr memory);
    }
}
