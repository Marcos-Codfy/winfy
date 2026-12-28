using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Redes Wi-Fi pela interface do próprio Windows (wlanapi).</summary>
    sealed class WindowsWifi : IWifi, IDisposable
    {
        const int Item = 628;
        IntPtr handle;
        readonly WifiAntennas antennas = new WifiAntennas();
        int lastFailure; // o motivo detalhado vem num aviso anterior ao do fim da tentativa
        readonly WlanApi.Notice notice; // guardado para o coletor de lixo não apagar enquanto o Windows usa

        public event Action<string, WifiResult> Ended = delegate { };
        public event Action Scanned = delegate { };
        public WifiAccess Access { get; private set; }

        public WindowsWifi()
        {
            notice = OnNotice;
        }

        // Abre só quando alguém pede a lista: quem não usa Wi-Fi não paga por isso.
        bool Card(out Guid id)
        {
            id = Guid.Empty;
            int version;
            IntPtr list;
            if (handle == IntPtr.Zero)
            {
                if (WlanApi.WlanOpenHandle(2, IntPtr.Zero, out version, out handle) != 0)
                {
                    handle = IntPtr.Zero;
                    Access = WifiAccess.NoCard;
                    return false;
                }
                int before;
                WlanApi.WlanRegisterNotification(handle, 8, false, notice, IntPtr.Zero, IntPtr.Zero, out before);
            }
            if (WlanApi.WlanEnumInterfaces(handle, IntPtr.Zero, out list) != 0)
            {
                Access = WifiAccess.NoCard;
                return false;
            }
            try
            {
                if (Marshal.ReadInt32(list) == 0)
                {
                    Access = WifiAccess.NoCard;
                    return false;
                }
                id = (Guid)Marshal.PtrToStructure(list + 8, typeof(Guid));
                return true;
            }
            finally
            {
                WlanApi.WlanFreeMemory(list);
            }
        }

        public WifiNetwork[] Read()
        {
            Guid card;
            IntPtr list;
            if (!Card(out card))
                return new WifiNetwork[0];
            int code = WlanApi.WlanGetAvailableNetworkList(handle, ref card, 0, IntPtr.Zero, out list);
            Access = code == WlanApi.Denied ? WifiAccess.NoLocation : WifiAccess.Ready;
            if (code != 0)
                return new WifiNetwork[0];
            try
            {
                var found = new Dictionary<string, WifiNetwork>();
                for (int i = 0, n = Marshal.ReadInt32(list); i < n; i++)
                {
                    IntPtr p = list + 8 + i * Item;
                    string profile = Marshal.PtrToStringUni(p);
                    string name = WlanApi.Name(p + 512);
                    if (name == "")
                        continue; // rede escondida: entra pelas Configurações
                    int quality = Marshal.ReadInt32(p, 604),
                        method = Marshal.ReadInt32(p, 612),
                        flags = Marshal.ReadInt32(p, 620);
                    var net = new WifiNetwork
                    {
                        Name = name,
                        Bars =
                            quality >= 75 ? 4
                            : quality >= 50 ? 3
                            : quality >= 25 ? 2
                            : 1,
                        Method = method,
                        Safety = Safety(Marshal.ReadInt32(p, 608) != 0, method),
                        Known = profile != "",
                        Connected = (flags & 1) != 0,
                    };
                    WifiNetwork other; // a mesma rede vem duas vezes quando tem perfil salvo
                    if (found.TryGetValue(name, out other))
                    {
                        net.Known |= other.Known;
                        net.Connected |= other.Connected;
                        net.Bars = Math.Max(net.Bars, other.Bars);
                    }
                    found[name] = net;
                }
                return antennas.Hear(handle, card, found);
            }
            finally
            {
                WlanApi.WlanFreeMemory(list);
            }
        }

        static WifiSafety Safety(bool secure, int method)
        {
            if (!secure || method == 1 || method == 10)
                return WifiSafety.Open;
            return method == 4 || method == 7 || method == 9 ? WifiSafety.Password : WifiSafety.Company;
        }

        public void Scan()
        {
            Guid card;
            if (Card(out card))
                WlanApi.WlanScan(handle, ref card, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        }

        public bool Connect(WifiNetwork n, string password, bool automatic)
        {
            Guid card;
            if (!Card(out card))
                return false;
            if (!n.Known || password != null)
            {
                int reason;
                string xml = WifiProfile.Of(n, password, automatic);
                int code = WlanApi.WlanSetProfile(handle, ref card, 0, xml, null, true, IntPtr.Zero, out reason);
                if (code == WlanApi.Denied)
                    code = WlanApi.WlanSetProfile(handle, ref card, 2, xml, null, true, IntPtr.Zero, out reason); // só para este usuário
                if (code != 0)
                    return false;
            }
            IntPtr name = Marshal.StringToHGlobalUni(n.Name);
            try
            {
                var how = new WlanApi.Connection { Profile = name, Bss = 1 };
                return WlanApi.WlanConnect(handle, ref card, ref how, IntPtr.Zero) == 0;
            }
            finally
            {
                Marshal.FreeHGlobal(name);
            }
        }

        public void Disconnect()
        {
            Guid card;
            if (Card(out card))
                WlanApi.WlanDisconnect(handle, ref card, IntPtr.Zero);
        }

        public void Forget(string name)
        {
            Guid card;
            if (Card(out card))
                WlanApi.WlanDeleteProfile(handle, ref card, name, IntPtr.Zero);
        }

        void OnNotice(IntPtr data, IntPtr context)
        {
            int code = Marshal.ReadInt32(data, 4),
                size = Marshal.ReadInt32(data, 24);
            IntPtr body = Marshal.ReadIntPtr(data, 32);
            if (code == 7 || code == 8)
            {
                Scanned();
                return;
            } // procura terminada, com ou sem sucesso
            if (code != 10 && code != 11 && code != 21 || body == IntPtr.Zero || size < 564)
                return;
            int reason = Marshal.ReadInt32(body, 560);
            string name = WlanApi.Name(body + 516);
            if (code == 11)
            {
                lastFailure = reason;
                return;
            }
            if (code == 21)
            {
                Ended(name, WifiResult.Dropped);
                return;
            }
            var result = Judge(reason);
            if (result == WifiResult.Failed && Judge(lastFailure) == WifiResult.WrongPassword)
                result = WifiResult.WrongPassword;
            lastFailure = 0;
            Ended(name, result);
        }

        /// <summary>De 0x48000 a 0x4FFFF ficam as falhas de segurança ao conectar, quase sempre senha errada.</summary>
        public static WifiResult Judge(int reason)
        {
            return reason == 0 ? WifiResult.Connected
                : reason >= 0x48000 && reason < 0x50000 ? WifiResult.WrongPassword
                : WifiResult.Failed;
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero)
                WlanApi.WlanCloseHandle(handle, IntPtr.Zero);
            handle = IntPtr.Zero;
        }
    }
}
