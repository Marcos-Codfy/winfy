using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Lista o que existe na área de trabalho e na barra, para a prévia usar os ícones reais.</summary>
    static class DesktopItems
    {
        public static object Read(Catalog catalog)
        {
            string user = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
            string pins = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"
            );
            return new
            {
                folders = Folders(user).ToArray(),
                files = Files(user, catalog).Concat(Files(common, catalog)).ToArray(),
                pins = Files(pins, catalog).ToArray(),
            };
        }

        /// <summary>Vazio se a área de trabalho não existir, como em um perfil novo ou com a pasta movida.</summary>
        public static IEnumerable<string> Folders(string dir)
        {
            return Directory.Exists(dir) ? Visible(new DirectoryInfo(dir).GetDirectories()).Select(d => d.Name) : new string[0];
        }

        static IEnumerable<object> Files(string dir, Catalog catalog)
        {
            if (!Directory.Exists(dir))
                return new object[0];
            return Visible(new DirectoryInfo(dir).GetFiles())
                .Select(f =>
                {
                    bool shortcut = f.Extension == ".lnk" || f.Extension == ".url";
                    var app = catalog.apps.FirstOrDefault(a => a.files.Contains(f.FullName, StringComparer.OrdinalIgnoreCase));
                    var type = catalog.types.FirstOrDefault(t => t.extensions.Contains(f.Extension.ToLowerInvariant()));
                    byte[] png = app == null && type == null ? ItemImage.CurrentPng(f.FullName) : null; // fora do catálogo: ícone atual
                    return (object)
                        new
                        {
                            name = shortcut ? Path.GetFileNameWithoutExtension(f.Name) : f.Name,
                            app = app == null ? null : app.id,
                            type = type == null ? null : type.key,
                            icon = png == null ? null : "data:image/png;base64," + Convert.ToBase64String(png),
                        };
                });
        }

        static IEnumerable<T> Visible<T>(IEnumerable<T> items)
            where T : FileSystemInfo
        {
            return items
                .Where(i => (i.Attributes & FileAttributes.Hidden) == 0)
                .OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase);
        }
    }
}
