using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Winfy.Theme.Domain;

namespace Winfy.App.Application
{
    /// <summary>
    /// Transforma a mensagem da página no pedido de aplicação. A página só diz qual ícone usar: os caminhos vêm sempre do
    /// catálogo lido neste computador.
    /// </summary>
    static class ThemeRequestReader
    {
        /// <param name="stored">Conjuntos de ícones já gravados: assinatura e pasta.</param>
        public static ThemeRequest Read(Dictionary<string, object> m, Catalog catalog, Dictionary<string, string> stored)
        {
            var r = new ThemeRequest
            {
                Wallpaper = (string)m["wallpaper"],
                Palette = ((ArrayList)m["palette"]).Cast<string>().ToArray(),
                LightApps = (bool)m["lightApps"],
                LightSystem = (bool)m["lightSystem"],
                SolidTaskbar = (bool)m["solidTaskbar"],
                TaskbarAlpha = Convert.ToByte(m["taskbarAlpha"]),
                ColorTaskbar = (bool)m["colorTaskbar"],
                ColorTitles = (bool)m["colorTitles"],
                TaskbarLeft = (bool)m["taskbarLeft"],
                Islands = (bool)m["islands"],
                Tray = Text(m, "tray"),
                BarLook = Text(m, "barLook"),
                Notices = Text(m, "notices"),
                Wheels = Text(m, "wheels"),
                Terminal = (bool)m["terminal"],
                IconKey = Text(m, "iconKey"),
            };
            if (r.IconKey == null)
                return r; // ícones originais
            if (m["icons"] != null)
                r.Icons = Icons((Dictionary<string, object>)m["icons"]);
            else if (!stored.TryGetValue(r.IconKey, out r.IconDir))
                throw new InvalidOperationException("Os ícones guardados mudaram. Abra o Winfy de novo e aplique.");
            foreach (var f in (Dictionary<string, object>)m["folders"])
                r.Folders[f.Key] = (string)f.Value;
            r.StartIcon = (bool)m["startIcon"];
            if ((bool)m["programs"])
                AddPrograms(r, (Dictionary<string, object>)m["types"], catalog);
            return r;
        }

        static void AddPrograms(ThemeRequest r, Dictionary<string, object> types, Catalog catalog)
        {
            var names = new HashSet<string>(
                r.Icons != null ? r.Icons.Keys : Directory.GetFiles(r.IconDir, "*.ico").Select(Path.GetFileNameWithoutExtension)
            );
            foreach (var app in catalog.apps.Where(a => names.Contains(a.id)))
            {
                foreach (string file in app.files)
                    r.Shortcuts[file] = app.id;
                foreach (var s in app.store)
                    r.StoreApps[s] = app.id;
            }
            foreach (var t in types)
                if (t.Key == "Unknown" || catalog.types.Any(c => c.key == t.Key))
                    r.Types[t.Key] = (string)t.Value;
        }

        static Dictionary<string, List<KeyValuePair<int, byte[]>>> Icons(Dictionary<string, object> raw)
        {
            return raw.ToDictionary(
                icon => icon.Key,
                icon =>
                    ((IEnumerable)icon.Value)
                        .Cast<Dictionary<string, object>>()
                        .Select(i => new KeyValuePair<int, byte[]>(Convert.ToInt32(i["size"]), Convert.FromBase64String((string)i["data"])))
                        .ToList()
            );
        }

        static string Text(Dictionary<string, object> m, string key)
        {
            object value;
            return m.TryGetValue(key, out value) ? value as string : null;
        }
    }
}
