using System;
using System.Management;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Brilho da tela do notebook. Monitores externos não aceitam este comando.</summary>
    sealed class WmiBrightness : IBrightness
    {
        public double Level
        {
            get
            {
                try
                {
                    using (
                        var q = new ManagementObjectSearcher(
                            @"root\wmi",
                            "select CurrentBrightness from WmiMonitorBrightness where Active=true"
                        )
                    )
                    using (var list = q.Get())
                        foreach (ManagementObject o in list)
                            using (o)
                                return Convert.ToInt32(o["CurrentBrightness"]) / 100.0;
                }
                catch (ManagementException) { } // computador sem tela interna
                return -1;
            }
            set
            {
                using (var q = new ManagementObjectSearcher(@"root\wmi", "select * from WmiMonitorBrightnessMethods where Active=true"))
                using (var list = q.Get())
                    foreach (ManagementObject o in list)
                        using (o)
                            o.InvokeMethod("WmiSetBrightness", new object[] { 0u, (byte)Math.Round(value * 100) });
            }
        }
    }
}
