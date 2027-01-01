using System;
using Winfy.Startup.Domain;
using Winfy.Startup.Infrastructure;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Tests
{
    /// <summary>De onde vem a internet e a abertura junto com o Windows.</summary>
    static class NetTests
    {
        public static void Run(Action<string, bool> check)
        {
            check(
                "celular no USB não é cabo",
                NetLinks.Of(false, "SAMSUNG Mobile USB Remote NDIS Network Device") == NetLink.Phone
                    && NetLinks.Of(false, "Remote NDIS based Internet Sharing Device") == NetLink.Phone
                    && NetLinks.Of(false, "Apple Mobile Device Ethernet") == NetLink.Phone
            );
            check(
                "cabo de verdade, inclusive por adaptador USB",
                NetLinks.Of(false, "Realtek PCIe GbE Family Controller") == NetLink.Cable
                    && NetLinks.Of(false, "ASIX USB to Gigabit Ethernet Family Adapter") == NetLink.Cable
            );
            check(
                "placas virtuais e VPN não viram cabo",
                NetLinks.Of(false, "VMware Virtual Ethernet Adapter for VMnet8") == NetLink.Other
                    && NetLinks.Of(false, "Hyper-V Virtual Ethernet Adapter") == NetLink.Other
                    && NetLinks.Of(false, "Tailscale Tunnel") == NetLink.Other
            );
            check("Wi-Fi é Wi-Fi", NetLinks.Of(true, null) == NetLink.Wifi);
            check(
                "nome sem o número do Windows",
                NetLinks.Plain("Rede 2", "Rede") == "Rede"
                    && NetLinks.Plain("Casa 2", "Casa 2") == "Casa 2"
                    && NetLinks.Plain("Rede 5G", "Rede") == "Rede 5G"
                    && NetLinks.Plain("Rede", null) == "Rede"
                    && NetLinks.Plain(null, "x") == ""
            );

            var pc = new FakePc();
            var run = new FakeRunner { Now = 1000 };
            var s = new TrayService(pc.All, run, run);
            s.Poll();
            run.Drain();
            check("Wi-Fi mostra o nome da rede", NetLinks.Detail(s.State) == "Rede de teste" && NetLinks.Title(s.State.Link) == "Wi-Fi");
            string told = "";
            s.Told += (icon, on) => told += icon + on + " ";
            pc.Cord = NetLink.Phone;
            run.Now += 3000;
            s.PanelOpened();
            run.Drain();
            check(
                "celular tem nome e ícone próprios",
                NetLinks.Title(s.State.Link) == "Celular"
                    && NetLinks.Detail(s.State) == "Pelo USB"
                    && NetLinks.Icon(s.State.Link) == "phone"
                    && told == "phoneTrue "
            );
            run.Now += 3000;
            s.ToggleWifi();
            check(
                "desligar o Wi-Fi não derruba a internet do celular",
                !s.State.WifiOn && s.State.Connected && s.State.Link == NetLink.Phone
            );
            run.Drain();
            pc.Cord = NetLink.None;
            run.Now += 3000;
            s.PanelOpened();
            run.Drain();
            check(
                "sem celular e sem Wi-Fi",
                !s.State.Connected && NetLinks.Detail(s.State) == "Desligado" && NetLinks.Icon(s.State.Link) == "wifi"
            );

            var retry = new StartRetry(1000);
            check("sem falha não tenta de novo", !retry.Due(99999));
            retry.Failed(2000);
            check("espera antes de tentar", !retry.Due(3000) && retry.Due(4000) && !retry.Due(9000));
            retry.Failed(200000);
            check("depois do começo não insiste", !retry.Due(300000));
            var xml = new System.Xml.XmlDocument();
            xml.LoadXml(LoginTask.Xml("PC\\Zé & Cia", "C:\\Pasta & outra\\Winfy.exe", "--barra").Replace("encoding=\"UTF-16\"", ""));
            check(
                "tarefa aceita nomes com símbolos",
                xml.GetElementsByTagName("Command")[0].InnerText == "C:\\Pasta & outra\\Winfy.exe"
                    && xml.GetElementsByTagName("ExecutionTimeLimit")[0].InnerText == "PT0S"
            );
        }
    }
}
