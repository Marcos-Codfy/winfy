using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Winfy.Tray.Domain
{
    /// <summary>De onde vem a internet. Phone: celular dividindo a conexão pelo cabo USB. Other: VPN ou placa virtual.</summary>
    enum NetLink
    {
        None,
        Wifi,
        Cable,
        Phone,
        Other,
    }

    /// <summary>
    /// O Windows chama de "Ethernet" tudo o que não é Wi-Fi: cabo de rede, celular no USB, VPN e placas do VMware e do WSL.
    /// Aqui cada um volta a ser o que é.
    /// </summary>
    static class NetLinks
    {
        static readonly string[] Phones = { "remote ndis", "rndis", "mobile usb", "apple mobile device", "usbncm" };
        static readonly string[] Virtual =
        {
            "vmware",
            "virtualbox",
            "hyper-v",
            "virtual",
            "tailscale",
            "wireguard",
            "wintun",
            "tap-windows",
            "vpn",
            "tunnel",
            "wan miniport",
        };

        /// <param name="adapter">Descrição da placa que está levando a internet.</param>
        public static NetLink Of(bool wlan, string adapter)
        {
            if (wlan)
                return NetLink.Wifi;
            string name = (adapter ?? "").ToLowerInvariant();
            if (Phones.Any(name.Contains))
                return NetLink.Phone;
            return Virtual.Any(name.Contains) ? NetLink.Other : NetLink.Cable;
        }

        /// <summary>O Windows numera a rede quando já conheceu outra igual ("Casa 2"); na tela vale o nome que a pessoa deu.</summary>
        public static string Plain(string profile, string original)
        {
            if (string.IsNullOrEmpty(original) || profile == null || !profile.StartsWith(original, StringComparison.Ordinal))
                return profile ?? "";
            return Regex.IsMatch(profile.Substring(original.Length), @"^ \d+$") ? original : profile;
        }

        public static string Icon(NetLink link)
        {
            return link == NetLink.Phone ? "phone"
                : link == NetLink.Cable ? "screen"
                : "wifi";
        }

        public static string Title(NetLink link)
        {
            return link == NetLink.Phone ? "Celular"
                : link == NetLink.Cable ? "Rede"
                : "Wi-Fi";
        }

        public static string Detail(TrayState s)
        {
            if (s.Link == NetLink.Phone)
                return "Pelo USB";
            if (s.Link == NetLink.Cable)
                return "Por cabo";
            if (!s.WifiOn)
                return "Desligado";
            return s.Link == NetLink.Wifi ? s.Network
                : s.Link == NetLink.Other ? "Conectado"
                : "Sem rede";
        }
    }
}
