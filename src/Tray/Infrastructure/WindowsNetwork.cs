using System;
using System.Linq;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using Windows.Networking.Connectivity;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Rede em uso, lida do Windows. Com Wi-Fi e outra rede ao mesmo tempo, o Wi-Fi é o que aparece.</summary>
    sealed class WindowsNetwork : INetwork
    {
        const int WifiCard = 71;
        const string Known = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Profiles\";
        string adapterId = "",
            adapterName = ""; // a descrição da placa não muda: só é procurada quando a placa é outra

        const int Recheck = 15; // leituras até conferir mesmo sem aviso
        ConnectionProfile shown;
        NetLink link;
        string name = "";
        int left;
        volatile bool changed = true;

        public WindowsNetwork()
        {
            NetworkInformation.NetworkStatusChanged += delegate
            {
                changed = true;
            };
        }

        /// <summary>Procurar a rede em uso é caro; o Windows avisa quando ela muda, e entre um aviso e outro vale a última.</summary>
        public void Read(TrayState s)
        {
            if (changed || --left < 0)
            {
                changed = false;
                left = 0;
                Find();
                left = Recheck;
            } // se falhar, tenta de novo na próxima leitura
            s.Connected = shown != null;
            s.Link = link;
            s.Network = name;
            s.WifiOn = link == NetLink.Wifi || new WindowsRadios().IsOn(RadioKind.Wifi) == true;
            s.Bars = link == NetLink.Wifi ? shown.GetSignalBars() ?? (byte)4 : 4;
        }

        void Find()
        {
            var internet = NetworkInformation.GetInternetConnectionProfile();
            shown =
                internet != null && IsWifi(internet)
                    ? internet
                    : NetworkInformation
                        .GetConnectionProfiles()
                        .FirstOrDefault(c => IsWifi(c) && c.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None)
                        ?? internet;
            if (shown == null)
            {
                link = NetLink.None;
                name = "";
                return;
            }
            bool wifi = IsWifi(shown);
            link = NetLinks.Of(wifi, wifi ? "" : Adapter(shown));
            name = wifi ? WifiName(shown) : shown.ProfileName ?? "";
        }

        static bool IsWifi(ConnectionProfile p)
        {
            return p.IsWlanConnectionProfile || p.NetworkAdapter != null && p.NetworkAdapter.IanaInterfaceType == WifiCard;
        }

        string Adapter(ConnectionProfile p)
        {
            if (p.NetworkAdapter == null)
                return "";
            string id = p.NetworkAdapter.NetworkAdapterId.ToString("B");
            if (id == adapterId)
                return adapterName;
            var card = NetworkInterface
                .GetAllNetworkInterfaces()
                .FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase));
            if (card == null)
                return ""; // acabou de ser desligada
            adapterId = id;
            return adapterName = card.Description;
        }

        // Nome dado pelo roteador. Sem permissão para lê-lo, vale o do Windows: o nome nunca pode impedir a rede de aparecer.
        static string WifiName(ConnectionProfile p)
        {
            try
            {
                string ssid = p.WlanConnectionProfileDetails == null ? "" : p.WlanConnectionProfileDetails.GetConnectedSsid();
                if (!string.IsNullOrEmpty(ssid))
                    return ssid;
            }
            catch (Exception) { }
            try
            {
                return NetLinks.Plain(p.ProfileName, Original(p));
            }
            catch (Exception)
            {
                return p.ProfileName ?? "";
            }
        }

        static string Original(ConnectionProfile p)
        {
            if (p.NetworkAdapter == null)
                return null;
            using (var k = Registry.LocalMachine.OpenSubKey(Known + p.NetworkAdapter.NetworkItem.NetworkId.ToString("B")))
                return k == null ? null : k.GetValue("Description") as string;
        }
    }
}
