using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Aparelhos Bluetooth pareados. Fones e caixas aceitam conectar e desconectar pelo serviço de som.</summary>
    sealed class WindowsGadgets : IGadgets
    {
        const string On = "System.Devices.Aep.IsConnected",
            Box = "System.Devices.Aep.ContainerId",
            Major = "System.Devices.Aep.Bluetooth.Cod.Major",
            Minor = "System.Devices.Aep.Bluetooth.Cod.Minor",
            Look = "System.Devices.Aep.Bluetooth.Le.Appearance.Category";

        public Gadget[] Read()
        {
            var sounds = new HashSet<string>(
                AudioDevices.List(AudioDevices.All, AudioDevices.Any).Select(AudioDevices.Container).Where(c => c != "")
            );
            var found = new Dictionary<string, Gadget>();
            foreach (
                string filter in new[]
                {
                    BluetoothDevice.GetDeviceSelectorFromPairingState(true),
                    BluetoothLEDevice.GetDeviceSelectorFromPairingState(true),
                }
            )
            foreach (
                var d in Async.Get(
                    DeviceInformation.FindAllAsync(filter, new[] { On, Box, Major, Minor, Look }, DeviceInformationKind.AssociationEndpoint)
                )
            )
            {
                var p = d.Properties;
                object box = Value(p, Box);
                string key = box is Guid ? box.ToString() : d.Id;
                Gadget same;
                var g = new Gadget
                {
                    Id = d.Id,
                    Name = d.Name,
                    Container = key,
                    Connected = Value(p, On) as bool? == true,
                    Kind = Kind(Number(p, Major), Number(p, Minor), Number(p, Look)),
                };
                if (sounds.Contains(key))
                {
                    g.CanConnect = true;
                    g.Kind = GadgetKind.Sound;
                }
                if (found.TryGetValue(key, out same))
                {
                    same.Connected |= g.Connected;
                    if (same.Kind == GadgetKind.Other)
                        same.Kind = g.Kind;
                } // o mesmo aparelho nos dois tipos de Bluetooth
                else
                    found[key] = g;
            }
            return found.Values.OrderByDescending(g => g.Connected).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        static object Value(IReadOnlyDictionary<string, object> p, string name)
        {
            object v;
            return p.TryGetValue(name, out v) ? v : null;
        }

        static int Number(IReadOnlyDictionary<string, object> p, string name)
        {
            object v = Value(p, name);
            return v == null ? 0 : Convert.ToInt32(v);
        }

        /// <summary>Classe do aparelho segundo o padrão Bluetooth.</summary>
        public static GadgetKind Kind(int major, int minor, int appearance)
        {
            if (major == 4)
                return GadgetKind.Sound;
            if (major == 2)
                return GadgetKind.Phone;
            if (major == 1)
                return GadgetKind.Computer;
            if (major == 5)
                return (minor & 0x10) != 0 ? GadgetKind.Keyboard
                    : (minor & 0x20) != 0 ? GadgetKind.Mouse
                    : GadgetKind.Other;
            return appearance == 15 ? GadgetKind.Mouse
                : appearance == 1 ? GadgetKind.Phone
                : appearance == 2 ? GadgetKind.Computer
                : GadgetKind.Other;
        }

        public bool Connect(Gadget gadget, bool on)
        {
            bool sent = false;
            foreach (
                var d in AudioDevices.List(AudioDevices.All, AudioDevices.Any).Where(d => AudioDevices.Container(d) == gadget.Container)
            )
            {
                var parts = AudioDevices.Service<ITopology>(d);
                IConnector plug;
                string other;
                if (parts == null || parts.GetConnector(0, out plug) != 0 || plug.GetDeviceIdConnectedTo(out other) != 0)
                    continue;
                var driver = AudioDevices.Service<IDriver>(AudioDevices.Find(other));
                int size;
                if (driver == null)
                    continue;
                var ask = new Ask
                {
                    Set = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"),
                    Id = on ? 0 : 1,
                    Flags = 1,
                };
                sent |= driver.KsProperty(ref ask, Marshal.SizeOf(ask), IntPtr.Zero, 0, out size) >= 0;
            }
            return sent;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Ask
        {
            public Guid Set;
            public int Id,
                Flags;
        }

        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ITopology
        {
            void A();

            [PreserveSig]
            int GetConnector(int index, out IConnector connector);
        }

        [ComImport, Guid("9c2c4058-23f5-41de-877a-df3af236a09e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IConnector
        {
            void A();
            void B();
            void C();
            void D();
            void E();
            void F();

            [PreserveSig]
            int GetConnectorIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id);

            [PreserveSig]
            int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDriver
        {
            [PreserveSig]
            int KsProperty(ref Ask property, int length, IntPtr data, int dataLength, out int returned);
        }
    }
}
