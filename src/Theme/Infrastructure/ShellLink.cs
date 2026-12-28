using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace Winfy.Theme.Infrastructure
{
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr data, uint flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int size);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int size);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int size);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int cmd);
        void SetShowCmd(int cmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLinkClass { }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropertyText value);
        void SetValue(ref PropertyKey key, ref PropertyText value);
        void Commit();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct PropertyKey
    {
        public Guid Format;
        public uint Id;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyText
    {
        public ushort Type,
            A,
            B,
            C;
        public IntPtr Text,
            Rest;
    }

    /// <summary>Lê e troca o ícone de um atalho (.lnk ou .url) sem mexer no resto dele.</summary>
    static class ShellLink
    {
        public static string Icon(string file)
        {
            var text = new StringBuilder(1024);
            if (IsUrl(file))
            {
                GetPrivateProfileString("InternetShortcut", "IconFile", "", text, text.Capacity, file);
                return text.ToString();
            }
            int index;
            Open(file, 0).GetIconLocation(text, text.Capacity, out index);
            return text.ToString();
        }

        public static string Target(string file)
        {
            if (IsUrl(file))
                return "";
            var text = new StringBuilder(1024);
            Open(file, 0).GetPath(text, text.Capacity, IntPtr.Zero, 0);
            return text.ToString();
        }

        public static void SetIcon(string file, string icon)
        {
            if (IsUrl(file))
            {
                if (
                    !WritePrivateProfileString("InternetShortcut", "IconFile", icon, file)
                    || !WritePrivateProfileString("InternetShortcut", "IconIndex", "0", file)
                )
                    throw new System.ComponentModel.Win32Exception();
                return;
            }
            var link = Open(file, 2);
            link.SetIconLocation(icon, 0);
            ((IPersistFile)link).Save(file, true);
        }

        /// <summary>Cria (ou substitui) um atalho para um app da Loja.</summary>
        /// <param name="identity">Identidade do atalho no menu Iniciar.</param>
        public static void CreateForApp(string file, string aumid, string identity, string icon)
        {
            IntPtr list,
                text = Marshal.StringToCoTaskMemUni(identity);
            int hr = SHParseDisplayName(@"shell:AppsFolder\" + aumid, IntPtr.Zero, out list, 0, IntPtr.Zero);
            if (hr != 0)
                throw new COMException("App não encontrado: " + aumid, hr);
            try
            {
                var link = (IShellLinkW)new ShellLinkClass();
                link.SetIDList(list);
                link.SetIconLocation(icon, 0);
                var key = new PropertyKey { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 }; // System.AppUserModel.ID
                var value = new PropertyText { Type = 31, Text = text };
                var store = (IPropertyStore)link;
                store.SetValue(ref key, ref value);
                store.Commit();
                ((IPersistFile)link).Save(file, true);
            }
            finally
            {
                Marshal.FreeCoTaskMem(list);
                Marshal.FreeCoTaskMem(text);
            }
        }

        /// <summary>App da Loja para onde o atalho aponta, ou nulo.</summary>
        public static string AppTarget(string file)
        {
            IntPtr list,
                name;
            Open(file, 0).GetIDList(out list);
            if (list == IntPtr.Zero)
                return null;
            try
            {
                if (SHGetNameFromIDList(list, 0x80018001, out name) != 0)
                    return null; // nome dentro da pasta de apps
                string text = Marshal.PtrToStringUni(name);
                Marshal.FreeCoTaskMem(name);
                return text.Contains("!") ? text : null;
            }
            finally
            {
                Marshal.FreeCoTaskMem(list);
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHParseDisplayName(string name, IntPtr context, out IntPtr list, uint attributes, IntPtr result);

        [DllImport("shell32.dll")]
        static extern int SHGetNameFromIDList(IntPtr list, uint kind, out IntPtr name);

        static bool IsUrl(string file)
        {
            return file.EndsWith(".url", StringComparison.OrdinalIgnoreCase);
        }

        static IShellLinkW Open(string file, int mode)
        {
            var link = (IShellLinkW)new ShellLinkClass();
            ((IPersistFile)link).Load(file, mode);
            return link;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern int GetPrivateProfileString(string section, string key, string fallback, StringBuilder text, int size, string file);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool WritePrivateProfileString(string section, string key, string value, string file);
    }
}
