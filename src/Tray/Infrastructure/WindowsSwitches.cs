using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// Economia de energia pelo mesmo aviso interno que as Configurações do Windows usam. Não é um comando público:
    /// por isso o estado é relido depois, e quem chama fica sabendo se não mudou.
    /// </summary>
    sealed class WindowsEnergySaver : ISwitch
    {
        const ulong Override = 0x41C6013DA3BC3075; // 1 liga, 2 desliga
        public bool? On
        {
            get
            {
                object v = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Power", "EnergySaverState", null);
                return v is int ? (int)v == 1 : (bool?)null;
            }
        }

        public bool Set(bool on)
        {
            int value = on ? 1 : 2;
            if (RtlPublishWnfStateData(Override, IntPtr.Zero, ref value, 4, IntPtr.Zero) < 0)
                return false;
            for (int i = 0; i < 40 && On != on; i++)
                System.Threading.Thread.Sleep(50);
            return On == on;
        }

        [DllImport("ntdll.dll")]
        static extern int RtlPublishWnfStateData(ulong state, IntPtr type, ref int data, int size, IntPtr scope);
    }

    /// <summary>Luz noturna: o Windows acompanha este valor do usuário e muda a tela quando ele é regravado.</summary>
    sealed class WindowsNightLight : ISwitch
    {
        const string Key =
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
        public bool? On
        {
            get { return NightLightRecord.IsOn(Registry.GetValue(Key, "Data", null) as byte[]); }
        }

        public bool Set(bool on)
        {
            if (!On.HasValue)
                return false; // formato desconhecido: não arrisca gravar
            Registry.SetValue(Key, "Data", NightLightRecord.Make(on, DateTime.UtcNow), RegistryValueKind.Binary);
            return On == on;
        }
    }

    /// <summary>Formato do registro da luz noturna: um envelope com data e, dentro, a marca de ligada.</summary>
    static class NightLightRecord
    {
        static readonly byte[] Head =  { 0x43, 0x42, 1, 0 },
            Outer =  { 0x43, 0x42, 1, 0, 0x0A, 2, 1, 0, 0x2A, 6 };

        /// <returns>Nulo se o conteúdo não é o esperado.</returns>
        public static bool? IsOn(byte[] data)
        {
            if (data == null || data.Length < 24 || !data.Take(Outer.Length).SequenceEqual(Outer))
                return null;
            int i = Outer.Length;
            while (i < data.Length && data[i] >= 128)
                i++; // data de tamanho variável
            i++;
            if (
                i + 8 > data.Length
                || data[i] != 0x2A
                || data[i + 1] != 0x2B
                || data[i + 2] != 0x0E
                || !data.Skip(i + 4).Take(4).SequenceEqual(Head)
            )
                return null;
            return data[i + 8] == 0x10;
        }

        public static byte[] Make(bool on, DateTime now)
        {
            var inner = new List<byte>(Head);
            if (on)
                inner.AddRange(new byte[] { 0x10, 0 });
            inner.AddRange(new byte[] { 0xD0, 0x0A, 2, 0xC6, 0x14 });
            inner.AddRange(Number((ulong)now.ToFileTimeUtc()));
            inner.Add(0);
            var all = new List<byte>(Outer);
            all.AddRange(Number((ulong)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds));
            all.AddRange(new byte[] { 0x2A, 0x2B, 0x0E, (byte)inner.Count });
            all.AddRange(inner);
            all.AddRange(new byte[4]);
            return all.ToArray();
        }

        static IEnumerable<byte> Number(ulong n)
        {
            for (; n > 127; n >>= 7)
                yield return (byte)(n | 128);
            yield return (byte)n;
        }
    }
}
