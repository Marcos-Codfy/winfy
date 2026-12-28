using System;
using System.Linq;
using System.Security;
using System.Text;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    static class WifiProfile
    {
        /// <summary>Perfil de rede no formato do Windows.</summary>
        public static string Of(WifiNetwork n, string password, bool automatic)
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
    }
}
