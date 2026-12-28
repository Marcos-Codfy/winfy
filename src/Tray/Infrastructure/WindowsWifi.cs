using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Redes Wi-Fi pela interface do próprio Windows (wlanapi).</summary>
    sealed class WindowsWifi : IWifi, IDisposable
    {
        const int Denied = 5,
            Item = 628,
            InterfaceItem = 532,
            Antenna = 360,
            Fresh = 45; // segundos: rede sem sinal há mais tempo saiu do alcance
        IntPtr handle;
        readonly Dictionary<string, KeyValuePair<long, WifiNetwork>> last = new Dictionary<string, KeyValuePair<long, WifiNetwork>>(); // quem falou há pouco e faltou só nesta procura
        int lastFailure; // o motivo detalhado vem num aviso anterior ao do fim da tentativa
        readonly Notice notice; // guardado para o coletor de lixo não apagar enquanto o Windows usa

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
                if (WlanOpenHandle(2, IntPtr.Zero, out version, out handle) != 0)
                {
                    handle = IntPtr.Zero;
                    Access = WifiAccess.NoCard;
                    return false;
                }
                int before;
                WlanRegisterNotification(handle, 8, false, notice, IntPtr.Zero, IntPtr.Zero, out before);
            }
            if (WlanEnumInterfaces(handle, IntPtr.Zero, out list) != 0)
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
                WlanFreeMemory(list);
            }
        }

        public WifiNetwork[] Read()
        {
            Guid card;
            IntPtr list;
            if (!Card(out card))
                return new WifiNetwork[0];
            int code = WlanGetAvailableNetworkList(handle, ref card, 0, IntPtr.Zero, out list);
            Access = code == Denied ? WifiAccess.NoLocation : WifiAccess.Ready;
            if (code != 0)
                return new WifiNetwork[0];
            try
            {
                var found = new Dictionary<string, WifiNetwork>();
                for (int i = 0, n = Marshal.ReadInt32(list); i < n; i++)
                {
                    IntPtr p = list + 8 + i * Item;
                    string profile = Marshal.PtrToStringUni(p);
                    int length = Math.Min(32, Marshal.ReadInt32(p, 512));
                    var raw = new byte[length];
                    Marshal.Copy(p + 516, raw, 0, length);
                    string name = Encoding.UTF8.GetString(raw).TrimEnd('\0');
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
                return Hear(card, found);
            }
            finally
            {
                WlanFreeMemory(list);
            }
        }

        // A lista do Windows guarda redes que já saíram do alcance e não separa a de casa da do vizinho (as duas "100%").
        // As antenas ouvidas dizem a força real e quando cada uma falou por último.
        WifiNetwork[] Hear(Guid card, Dictionary<string, WifiNetwork> found)
        {
            IntPtr list;
            if (WlanGetNetworkBssList(handle, ref card, IntPtr.Zero, 3, false, IntPtr.Zero, out list) != 0)
            {
                foreach (var n in found.Values)
                    n.Power = n.Bars * 12 - 100;
                return found.Values.ToArray();
            }
            try
            {
                var heard = new Dictionary<string, int>();
                var spoke = new Dictionary<string, long>();
                long now = DateTime.UtcNow.ToFileTimeUtc(),
                    old = now - Fresh * 10000000L;
                for (int i = 0, n = Marshal.ReadInt32(list, 4); i < n; i++)
                {
                    IntPtr p = list + 8 + i * Antenna;
                    int length = Math.Min(32, Marshal.ReadInt32(p));
                    var raw = new byte[length];
                    Marshal.Copy(p + 4, raw, 0, length);
                    long when = Marshal.ReadInt64(p, 80),
                        before;
                    if (when < old)
                        continue;
                    string name = Encoding.UTF8.GetString(raw).TrimEnd('\0');
                    int power = Marshal.ReadInt32(p, 56),
                        best;
                    if (!heard.TryGetValue(name, out best) || power > best)
                        heard[name] = power;
                    if (!spoke.TryGetValue(name, out before) || when > before)
                        spoke[name] = when;
                }
                foreach (var n in found.Values)
                {
                    int power;
                    if (heard.TryGetValue(n.Name, out power))
                    {
                        n.Power = power;
                        n.Bars =
                            power >= -62 ? 4
                            : power >= -72 ? 3
                            : power >= -82 ? 2
                            : 1;
                    }
                }
                lock (last)
                {
                    foreach (var n in found.Values)
                        if (heard.ContainsKey(n.Name))
                            last[n.Name] = new KeyValuePair<long, WifiNetwork>(spoke[n.Name], n);
                    foreach (string gone in last.Where(x => x.Value.Key < old).Select(x => x.Key).ToArray())
                        last.Remove(gone);
                    foreach (var x in last.Values)
                        if (!heard.ContainsKey(x.Value.Name) && !found.ContainsKey(x.Value.Name))
                        {
                            x.Value.Connected = false;
                            found[x.Value.Name] = x.Value;
                            heard[x.Value.Name] = x.Value.Power;
                        }
                }
                return found.Values.Where(n => n.Connected || heard.ContainsKey(n.Name)).ToArray();
            }
            finally
            {
                WlanFreeMemory(list);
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
                WlanScan(handle, ref card, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        }

        public bool Connect(WifiNetwork n, string password, bool automatic)
        {
            Guid card;
            if (!Card(out card))
                return false;
            if (!n.Known || password != null)
            {
                int reason;
                string xml = Profile(n, password, automatic);
                int code = WlanSetProfile(handle, ref card, 0, xml, null, true, IntPtr.Zero, out reason);
                if (code == Denied)
                    code = WlanSetProfile(handle, ref card, 2, xml, null, true, IntPtr.Zero, out reason); // só para este usuário
                if (code != 0)
                    return false;
            }
            IntPtr name = Marshal.StringToHGlobalUni(n.Name);
            try
            {
                var how = new Connection { Profile = name, Bss = 1 };
                return WlanConnect(handle, ref card, ref how, IntPtr.Zero) == 0;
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
                WlanDisconnect(handle, ref card, IntPtr.Zero);
        }

        public void Forget(string name)
        {
            Guid card;
            if (Card(out card))
                WlanDeleteProfile(handle, ref card, name, IntPtr.Zero);
        }

        /// <summary>Perfil de rede no formato do Windows.</summary>
        public static string Profile(WifiNetwork n, string password, bool automatic)
        {
            string auth = n.Method == 9 ? "WPA3SAE"
                : n.Method == 4 ? "WPAPSK"
                : n.Method == 10 ? "OWE"
                : n.Safety == WifiSafety.Open ? "open"
                : "WPA2PSK",
                cipher = auth == "open" ? "none" : "AES";
            bool raw = password != null && password.Length == 64 && password.All(Uri.IsHexDigit);
            string key =
                password == null
                    ? ""
                    : "<sharedKey><keyType>"
                        + (raw ? "networkKey" : "passPhrase")
                        + "</keyType><protected>false</protected><keyMaterial>"
                        + SecurityElement.Escape(password)
                        + "</keyMaterial></sharedKey>";
            string name = SecurityElement.Escape(n.Name),
                hex = BitConverter.ToString(Encoding.UTF8.GetBytes(n.Name)).Replace("-", "");
            return "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>"
                + name
                + "</name><SSIDConfig><SSID><hex>"
                + hex
                + "</hex><name>"
                + name
                + "</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>"
                + (automatic ? "auto" : "manual")
                + "</connectionMode><MSM><security><authEncryption><authentication>"
                + auth
                + "</authentication><encryption>"
                + cipher
                + "</encryption><useOneX>false</useOneX></authEncryption>"
                + key
                + "</security></MSM></WLANProfile>";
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
            int length = Math.Min(32, Marshal.ReadInt32(body, 516));
            var raw = new byte[length];
            Marshal.Copy(body + 520, raw, 0, length);
            int reason = Marshal.ReadInt32(body, 560);
            string name = Encoding.UTF8.GetString(raw);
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
                WlanCloseHandle(handle, IntPtr.Zero);
            handle = IntPtr.Zero;
        }

        delegate void Notice(IntPtr data, IntPtr context);

        [StructLayout(LayoutKind.Sequential)]
        struct Connection
        {
            public int Mode;
            public IntPtr Profile,
                Ssid,
                Bssids;
            public int Bss,
                Flags;
        }

        [DllImport("wlanapi.dll")]
        static extern int WlanOpenHandle(int client, IntPtr reserved, out int version, out IntPtr handle);

        [DllImport("wlanapi.dll")]
        static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll")]
        static extern int WlanGetAvailableNetworkList(IntPtr handle, ref Guid card, int flags, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll")]
        static extern int WlanGetNetworkBssList(
            IntPtr handle,
            ref Guid card,
            IntPtr name,
            int kind,
            bool secure,
            IntPtr reserved,
            out IntPtr list
        );

        [DllImport("wlanapi.dll")]
        static extern int WlanScan(IntPtr handle, ref Guid card, IntPtr name, IntPtr data, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        static extern int WlanConnect(IntPtr handle, ref Guid card, ref Connection how, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        static extern int WlanDisconnect(IntPtr handle, ref Guid card, IntPtr reserved);

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        static extern int WlanSetProfile(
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
        static extern int WlanDeleteProfile(IntPtr handle, ref Guid card, string name, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        static extern int WlanRegisterNotification(
            IntPtr handle,
            int source,
            bool ignoreRepeated,
            Notice callback,
            IntPtr context,
            IntPtr reserved,
            out int before
        );

        [DllImport("wlanapi.dll")]
        static extern void WlanFreeMemory(IntPtr memory);
    }
}
