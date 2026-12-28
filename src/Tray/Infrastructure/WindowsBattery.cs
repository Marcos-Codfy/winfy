using System;
using System.Windows.Forms;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    sealed class WindowsBattery : IBattery
    {
        public int Percent
        {
            get
            {
                var p = SystemInformation.PowerStatus;
                return (p.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 || p.BatteryLifePercent > 1
                    ? -1
                    : (int)Math.Round(p.BatteryLifePercent * 100);
            }
        }
        public bool Charging
        {
            get { return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online; }
        }
    }
}
