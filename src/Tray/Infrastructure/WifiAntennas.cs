using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// Força real das redes. A lista do Windows guarda as que já saíram do alcance e não separa a de casa da do vizinho
    /// (as duas "100%"); as antenas ouvidas dizem a potência e quando cada uma falou por último.
    /// </summary>
    sealed class WifiAntennas
    {
        const int Item = 360,
            Fresh = 45; // segundos: rede sem sinal há mais tempo saiu do alcance

        sealed class Voice
        {
            public int Power = int.MinValue;
            public long At;
        }

        // Quem falou há pouco e faltou só nesta procura.
        readonly Dictionary<string, KeyValuePair<long, WifiNetwork>> last = new Dictionary<string, KeyValuePair<long, WifiNetwork>>();

        /// <param name="found">Redes da lista do Windows, pelo nome.</param>
        /// <returns>Só as que estão ao alcance, com a força medida.</returns>
        public WifiNetwork[] Hear(IntPtr handle, Guid card, Dictionary<string, WifiNetwork> found)
        {
            long old = DateTime.UtcNow.ToFileTimeUtc() - Fresh * 10000000L;
            var heard = Listen(handle, card, old);
            if (heard == null)
            {
                foreach (var n in found.Values)
                    n.Power = n.Bars * 12 - 100;
                return found.Values.ToArray();
            }
            foreach (var n in found.Values)
            {
                Voice v;
                if (!heard.TryGetValue(n.Name, out v))
                    continue;
                n.Power = v.Power;
                n.Bars =
                    v.Power >= -62 ? 4
                    : v.Power >= -72 ? 3
                    : v.Power >= -82 ? 2
                    : 1;
            }
            var near = found.Values.Where(n => n.Connected || heard.ContainsKey(n.Name)).ToList();
            lock (last)
            {
                foreach (var n in found.Values.Where(n => heard.ContainsKey(n.Name)))
                    last[n.Name] = new KeyValuePair<long, WifiNetwork>(heard[n.Name].At, n);
                foreach (string gone in last.Where(x => x.Value.Key < old).Select(x => x.Key).ToArray())
                    last.Remove(gone);
                foreach (var n in last.Values.Select(x => x.Value).Where(n => !heard.ContainsKey(n.Name) && !found.ContainsKey(n.Name)))
                {
                    n.Connected = false;
                    near.Add(n);
                }
            }
            return near.ToArray();
        }

        // A antena mais forte de cada rede e a última vez que alguma delas falou. Nulo se o Windows não informar.
        static Dictionary<string, Voice> Listen(IntPtr handle, Guid card, long old)
        {
            IntPtr list;
            if (WlanApi.WlanGetNetworkBssList(handle, ref card, IntPtr.Zero, 3, false, IntPtr.Zero, out list) != 0)
                return null;
            try
            {
                var heard = new Dictionary<string, Voice>();
                for (int i = 0, n = Marshal.ReadInt32(list, 4); i < n; i++)
                {
                    IntPtr p = list + 8 + i * Item;
                    long when = Marshal.ReadInt64(p, 80);
                    if (when < old)
                        continue;
                    string name = WlanApi.Name(p);
                    Voice v;
                    if (!heard.TryGetValue(name, out v))
                        heard[name] = v = new Voice();
                    v.Power = Math.Max(v.Power, Marshal.ReadInt32(p, 56));
                    v.At = Math.Max(v.At, when);
                }
                return heard;
            }
            finally
            {
                WlanApi.WlanFreeMemory(list);
            }
        }
    }
}
