using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// Carga dos aparelhos Bluetooth, no mesmo lugar em que as Configurações do Windows leem. Cada aparelho aparece em vários
    /// registros, um por serviço, ligados pelo mesmo código de conjunto. Só lê: não procura nem conecta nada.
    /// </summary>
    sealed class BluetoothNodes : IGadgetPower
    {
        static readonly string[] Families = { "BTHENUM", "BTHLE", "BTHLEDEVICE" };
        static readonly string[] SoundServices = { "{0000110B", "{0000110D", "{0000111E" }; // música, música e chamadas
        static readonly Key Battery = new Key { Set = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), Id = 2 },
            Connected = new Key { Set = new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), Id = 15 },
            Container = new Key { Set = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), Id = 2 },
            FriendlyName = new Key { Set = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 14 };

        public GadgetPower[] Read()
        {
            var found = new Dictionary<Guid, GadgetPower>();
            foreach (string id in Families.SelectMany(List))
            {
                int node;
                byte[] set;
                if (CM_Locate_DevNode(out node, id, 0) != 0 || (set = Value(node, Container)) == null || set.Length != 16)
                    continue;
                var key = new Guid(set);
                GadgetPower g;
                if (!found.TryGetValue(key, out g))
                    found[key] = g = new GadgetPower { Container = key.ToString() };
                byte[] charge = Value(node, Battery),
                    on = Value(node, Connected),
                    name = Value(node, FriendlyName);
                if (charge != null && charge.Length > 0 && charge[0] <= 100)
                    g.Battery = charge[0];
                g.Connected |= on != null && on.Length > 0 && on[0] != 0;
                g.Sound |= SoundServices.Any(s => id.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0);
                if (name != null && id.IndexOf(@"\DEV_", StringComparison.OrdinalIgnoreCase) >= 0)
                    g.Name = Encoding.Unicode.GetString(name).TrimEnd('\0');
            }
            return found.Values.ToArray();
        }

        static string[] List(string family)
        {
            const int ByFamily = 1,
                OnlyPresent = 0x100;
            int size;
            if (CM_Get_Device_ID_List_Size(out size, family, ByFamily | OnlyPresent) != 0 || size < 2)
                return new string[0];
            var text = new char[size];
            return CM_Get_Device_ID_List(family, text, size, ByFamily | OnlyPresent) != 0
                ? new string[0]
                : new string(text).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        static byte[] Value(int node, Key key)
        {
            int type,
                size = 512;
            var data = new byte[size];
            if (CM_Get_DevNode_Property(node, ref key, out type, data, ref size, 0) != 0)
                return null;
            Array.Resize(ref data, size);
            return data;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Key
        {
            public Guid Set;
            public int Id;
        }

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_List_SizeW")]
        static extern int CM_Get_Device_ID_List_Size(out int size, string filter, int flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_ID_ListW")]
        static extern int CM_Get_Device_ID_List(string filter, [Out] char[] list, int size, int flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Locate_DevNodeW")]
        static extern int CM_Locate_DevNode(out int node, string id, int flags);

        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_PropertyW")]
        static extern int CM_Get_DevNode_Property(int node, ref Key key, out int type, [Out] byte[] data, ref int size, int flags);
    }
}
