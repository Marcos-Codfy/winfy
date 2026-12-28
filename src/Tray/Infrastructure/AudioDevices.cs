using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Aparelhos de som do Windows (Core Audio): lista, nomes e serviços de cada um.</summary>
    public static class AudioDevices
    {
        public const int Active = 1,
            Any = 15,
            Playback = 0,
            All = 2;
        static readonly Guid Names = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
            Interface = new Guid("026e516e-b814-414b-83cd-856d6fef4822"),
            ContainerSet = new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c");

        public static IEnumerable<IDevice> List(int flow, int states)
        {
            var e = (IEnumerator)Maker();
            ICollection all;
            int n;
            if (e.EnumAudioEndpoints(flow, states, out all) != 0 || all.GetCount(out n) != 0)
                yield break;
            for (int i = 0; i < n; i++)
            {
                IDevice d;
                if (all.Item(i, out d) == 0)
                    yield return d;
            }
        }

        public static IDevice Default()
        {
            IDevice d;
            return ((IEnumerator)Maker()).GetDefaultAudioEndpoint(Playback, 1, out d) == 0 ? d : null;
        }

        public static IDevice Find(string id)
        {
            IDevice d;
            return ((IEnumerator)Maker()).GetDevice(id, out d) == 0 ? d : null;
        }

        public static string Id(IDevice d)
        {
            string id;
            return d != null && d.GetId(out id) == 0 ? id : "";
        }

        /// <summary>"Alto-falantes".</summary>
        public static string Name(IDevice d)
        {
            return Text(d, new Key { Set = Names, Id = 2 });
        }

        /// <summary>"Realtek Audio".</summary>
        public static string Maker(IDevice d)
        {
            return Text(d, new Key { Set = Interface, Id = 2 });
        }

        /// <summary>Código que liga o aparelho de som ao aparelho Bluetooth de onde ele vem.</summary>
        public static string Container(IDevice d)
        {
            var v = Property(d, new Key { Set = ContainerSet, Id = 2 });
            try
            {
                return v.Type == 72 ? ((Guid)Marshal.PtrToStructure(v.Data, typeof(Guid))).ToString() : "";
            }
            finally
            {
                PropVariantClear(ref v);
            }
        }

        static string Text(IDevice d, Key key)
        {
            var v = Property(d, key);
            try
            {
                return v.Type == 31 ? Marshal.PtrToStringUni(v.Data) : "";
            }
            finally
            {
                PropVariantClear(ref v);
            }
        }

        static Value Property(IDevice d, Key key)
        {
            IStore s;
            Value v;
            return d.OpenPropertyStore(0, out s) == 0 && s.GetValue(ref key, out v) == 0 ? v : new Value();
        }

        public static T Service<T>(IDevice d)
            where T : class
        {
            object o;
            var iid = typeof(T).GUID;
            return d != null && d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 ? (T)o : null;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Key
        {
            public Guid Set;
            public int Id;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Value
        {
            public short Type,
                A,
                B,
                C;
            public IntPtr Data,
                More;
        }

        [DllImport("ole32.dll")]
        static extern int PropVariantClear(ref Value value);

        /// <summary>Lista de aparelhos de som. Criada pelo identificador: duas classes com o mesmo no programa se atrapalham.</summary>
        public static object Maker()
        {
            return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int flow, int mask, out ICollection list);

            [PreserveSig]
            int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);

            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice device);

            [PreserveSig]
            int RegisterEndpointNotificationCallback(IDeviceCallback callback);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IDeviceCallback callback);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface ICollection
        {
            [PreserveSig]
            int GetCount(out int count);

            [PreserveSig]
            int Item(int index, out IDevice device);
        }

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IStore
        {
            [PreserveSig]
            int GetCount(out int count);

            [PreserveSig]
            int GetAt(int index, out Key key);

            [PreserveSig]
            int GetValue(ref Key key, out Value value);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object made);

            [PreserveSig]
            int OpenPropertyStore(int access, out IStore store);

            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
    }
}
