using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string path);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetMonitorDevicePathAt(uint index);
        uint GetMonitorDevicePathCount();
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out Rectangle rect);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
    }

    [ComImport, Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
    class DesktopWallpaperClass { }

    /// <summary>Papel de parede de cada monitor.</summary>
    sealed class WindowsWallpaper : IWallpaper
    {
        const string DesktopKey = @"Control Panel\Desktop";
        const int Fill = 4;
        readonly WallpaperStore store;
        readonly string copies;

        public WindowsWallpaper(string pictures, string dataDir)
        {
            store = new WallpaperStore(pictures, Path.Combine(dataDir, "fundos"));
            copies = Path.Combine(dataDir, "fundo_original");
        }

        static IDesktopWallpaper Screen()
        {
            return (IDesktopWallpaper)new DesktopWallpaperClass();
        }

        public string Keep(string key)
        {
            return store.Keep(key);
        }

        public void Trim()
        {
            store.Trim(1);
        }

        public void Snapshot(ThemeBackup into)
        {
            foreach (string name in new[] { "JPEGImportQuality", "AutoColorization" })
                into.Values.Add(RegistryValues.Read(DesktopKey, name));
            var screen = Screen();
            into.Position = screen.GetPosition();
            Directory.CreateDirectory(copies);
            uint count = screen.GetMonitorDevicePathCount();
            for (uint i = 0; i < count; i++)
            {
                string id = screen.GetMonitorDevicePathAt(i),
                    file = screen.GetWallpaper(id);
                if (string.IsNullOrEmpty(id) || !File.Exists(file))
                    continue;
                into.Wallpapers[id] = file;
                string copy = Path.Combine(copies, i + Path.GetExtension(file));
                File.Copy(file, copy, true);
                into.WallpaperCopies[file] = copy;
            }
        }

        public void Show(string file)
        {
            RegistryValues.Put(DesktopKey, "JPEGImportQuality", 100);
            RegistryValues.Put(DesktopKey, "AutoColorization", 0);
            var screen = Screen();
            if (screen.GetPosition() != Fill)
                screen.SetPosition(Fill);
            if (!Shows(screen, file))
                screen.SetWallpaper(null, file); // trocar o fundo faz a tela inteira ser redesenhada
        }

        static bool Shows(IDesktopWallpaper screen, string file)
        {
            for (uint i = 0; i < screen.GetMonitorDevicePathCount(); i++)
            {
                string id = screen.GetMonitorDevicePathAt(i);
                if (!string.IsNullOrEmpty(id) && !string.Equals(screen.GetWallpaper(id), file, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        public void Restore(ThemeBackup from)
        {
            var screen = Screen();
            screen.SetPosition(from.Position);
            var files = from.Wallpapers;
            if (files.Values.Distinct().Count() == 1) // mesma imagem em todos os monitores: uma troca só
                files = new Dictionary<string, string> { { "", files.Values.First() } };
            foreach (var pair in files)
            {
                string file = File.Exists(pair.Value) ? pair.Value : from.WallpaperCopies[pair.Value];
                try
                {
                    screen.SetWallpaper(pair.Key == "" ? null : pair.Key, file);
                }
                catch (COMException) { } // monitor que não está mais conectado
            }
        }
    }
}
