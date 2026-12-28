using System;
using System.Management;
using Winfy.Notice.Application;

namespace Winfy.Notice.Infrastructure
{
    /// <summary>O Windows avisa a cada mudança de brilho, sem precisar perguntar.</summary>
    sealed class WmiBrightnessEvents : IBrightnessEvents
    {
        ManagementEventWatcher watch;
        public event Action<double> Changed = delegate { };

        public WmiBrightnessEvents()
        {
            try
            {
                watch = new ManagementEventWatcher(
                    new ManagementScope(@"root\wmi"),
                    new EventQuery("select * from WmiMonitorBrightnessEvent")
                );
                watch.EventArrived += (s, e) => Changed(Convert.ToInt32(e.NewEvent["Brightness"]) / 100.0);
                watch.Start();
            }
            catch (ManagementException)
            {
                watch = null;
            } // computador sem tela interna
            catch (UnauthorizedAccessException)
            {
                watch = null;
            }
        }

        public void Dispose()
        {
            if (watch != null)
            {
                watch.Stop();
                watch.Dispose();
            }
            watch = null;
        }
    }
}
