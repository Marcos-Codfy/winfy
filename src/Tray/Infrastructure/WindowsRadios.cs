using System;
using System.Linq;
using System.Threading;
using Windows.Devices.Radios;
using Windows.Foundation;
using Winfy.Tray.Application;
using RadioKind = Winfy.Tray.Application.RadioKind;

namespace Winfy.Tray.Infrastructure
{
    static class Async
    {
        /// <summary>Espera uma operação do Windows. Só usar fora da linha de execução da tela.</summary>
        public static T Get<T>(IAsyncOperation<T> work)
        {
            for (int i = 0; i < 600 && work.Status == AsyncStatus.Started; i++)
                Thread.Sleep(5);
            if (work.Status != AsyncStatus.Completed)
                throw new TimeoutException("O Windows não respondeu: " + work.Status);
            return work.GetResults();
        }
    }

    sealed class WindowsRadios : IRadios
    {
        static Radio Find(RadioKind kind)
        {
            var want = kind == RadioKind.Wifi ? Windows.Devices.Radios.RadioKind.WiFi : Windows.Devices.Radios.RadioKind.Bluetooth;
            return Async.Get(Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == want);
        }

        public bool? IsOn(RadioKind kind)
        {
            var r = Find(kind);
            return r == null || r.State == RadioState.Disabled ? (bool?)null : r.State == RadioState.On;
        }

        public bool Set(RadioKind kind, bool on)
        {
            var r = Find(kind);
            if (r == null || Async.Get(Radio.RequestAccessAsync()) != RadioAccessStatus.Allowed)
                return false;
            var work = r.SetStateAsync(on ? RadioState.On : RadioState.Off);
            // Ligar o Bluetooth pode passar de 3 segundos. Demora não é recusa: a leitura seguinte mostra como ficou.
            for (int i = 0; i < 800 && work.Status == AsyncStatus.Started; i++)
                Thread.Sleep(5);
            return work.Status == AsyncStatus.Started
                || work.Status == AsyncStatus.Completed && work.GetResults() == RadioAccessStatus.Allowed;
        }
    }
}
