using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Por onde o som sai. A troca usa a mesma interface interna das Configurações do Windows.</summary>
    sealed class WindowsOutputs : IOutputs
    {
        public SoundOutput[] Read()
        {
            string now = AudioDevices.Id(AudioDevices.Default());
            return AudioDevices
                .List(AudioDevices.Playback, AudioDevices.Active)
                .Select(d => new SoundOutput
                {
                    Id = AudioDevices.Id(d),
                    Name = AudioDevices.Name(d),
                    Device = AudioDevices.Maker(d),
                })
                .Select(o =>
                {
                    o.Current = o.Id == now;
                    return o;
                })
                .ToArray();
        }

        public bool Choose(string id)
        {
            var policy = (IPolicy)new PolicyClass();
            bool ok = true;
            for (int role = 0; role < 3; role++)
                ok &= policy.SetDefaultEndpoint(id, role) == 0; // sistema, multimídia e chamadas
            return ok;
        }

        [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
        class PolicyClass { }

        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPolicy
        {
            void A();
            void B();
            void C();
            void D();
            void E();
            void F();
            void G();
            void H();
            void I();
            void J();

            [PreserveSig]
            int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        }
    }

    /// <summary>Volume de cada programa na saída atual, como no mixer do Windows.</summary>
    sealed class WindowsAppSounds : IAppSounds
    {
        public AppSound[] Read()
        {
            var list = new Dictionary<string, AppSound>();
            foreach (var s in Sessions())
            {
                float level;
                bool muted;
                var v = (IVolume)s.Value;
                if (v.GetMasterVolume(out level) != 0 || v.GetMute(out muted) != 0 || list.ContainsKey(s.Key))
                    continue;
                list[s.Key] = new AppSound
                {
                    Id = s.Key,
                    Name = Name(s.Key),
                    Level = level,
                    Muted = muted,
                };
            }
            return list.Values.OrderBy(a => a.Id == "0" ? 1 : 0).ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        public void Set(string id, double level, bool muted)
        {
            var none = Guid.Empty;
            foreach (var s in Sessions().Where(s => s.Key == id))
            {
                var v = (IVolume)s.Value;
                v.SetMasterVolume((float)level, ref none);
                v.SetMute(muted, ref none);
            }
        }

        static IEnumerable<KeyValuePair<string, IControl>> Sessions()
        {
            var manager = AudioDevices.Service<IManager>(AudioDevices.Default());
            ISessions all;
            int n;
            if (manager == null || manager.GetSessionEnumerator(out all) != 0 || all.GetCount(out n) != 0)
                yield break;
            for (int i = 0; i < n; i++)
            {
                IControl c;
                int state,
                    process;
                if (all.GetSession(i, out c) != 0 || c.GetState(out state) != 0 || state == 2)
                    continue; // 2: programa já fechado
                bool system = c.IsSystemSounds() == 0;
                if (c.GetProcessId(out process) < 0 && !system)
                    continue;
                yield return new KeyValuePair<string, IControl>(system ? "0" : process.ToString(), c);
            }
        }

        static string Name(string id)
        {
            if (id == "0")
                return "Sons do sistema";
            try
            {
                using (var p = Process.GetProcessById(int.Parse(id)))
                {
                    string title = "";
                    try
                    {
                        title = p.MainModule.FileVersionInfo.FileDescription;
                    }
                    catch (System.ComponentModel.Win32Exception) { } // programa protegido
                    return string.IsNullOrWhiteSpace(title) ? p.ProcessName : title.Trim();
                }
            }
            catch (ArgumentException)
            {
                return "Programa";
            }
            catch (InvalidOperationException)
            {
                return "Programa";
            }
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IManager
        {
            void A();
            void B();

            [PreserveSig]
            int GetSessionEnumerator(out ISessions list);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISessions
        {
            [PreserveSig]
            int GetCount(out int count);

            [PreserveSig]
            int GetSession(int index, out IControl session);
        }

        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IControl
        {
            [PreserveSig]
            int GetState(out int state);
            void B();
            void C();
            void D();
            void E();
            void F();
            void G();
            void H();
            void I();
            void J();
            void K();

            [PreserveSig]
            int GetProcessId(out int id);

            [PreserveSig]
            int IsSystemSounds();
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume
        {
            [PreserveSig]
            int SetMasterVolume(float level, ref Guid context);

            [PreserveSig]
            int GetMasterVolume(out float level);

            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);

            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
    }
}
