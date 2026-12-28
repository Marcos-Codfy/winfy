using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Tipos de arquivo deste computador e o programa que abre cada um.</summary>
    static class FileTypes
    {
        // Usam ícone próprio de cada arquivo ou são atalhos: trocar esconderia informação.
        static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe",
            ".lnk",
            ".url",
            ".ico",
            ".cur",
            ".ani",
            ".scr",
            ".pif",
            ".scf",
            ".cpl",
            ".msc",
            ".website",
            ".appref-ms",
            ".library-ms",
            ".search-ms",
            ".searchconnector-ms",
            ".settingcontent-ms",
            ".mapimail",
            ".desklink",
            ".zfsendtotarget",
            ".mydocs",
            ".contact",
            ".group",
            ".symlink",
        };

        // Tipos comuns em desenvolvimento e mídia, mesmo sem registro no Windows.
        static readonly string[] Common = (
            ".txt .log .ini .cfg .conf .md .pdf .doc .docx .odt .rtf .xls .xlsx .csv .ods .ppt .pptx .odp .zip .rar .7z .tar .gz .iso .html .htm .css .scss .js .mjs .cjs .ts .jsx .tsx .vue "
            + ".json .xml .yml .yaml .toml .lock .env .gitignore .gitattributes .properties .gradle .kts .kt .java .jar .dart .py .ipynb .cs .c .h .cpp .hpp .php .rb .go .rs .swift .sql .db .sqlite .sh .ps1 .psm1 .bat .cmd .reg "
            + ".png .jpg .jpeg .webp .gif .bmp .tif .tiff .heic .avif .svg .psd .ai .mp3 .wav .ogg .flac .m4a .aac .wma .mp4 .mkv .mov .avi .webm .wmv .m4v .apk .msi .dll .sys .ttf .otf .woff .woff2 .torrent .skp .layout .osp .aup3 .vmx .vmdk .webmanifest .iml .metadata"
        ).Split(' ');

        public static List<FileTypeEntry> Read(Dictionary<string, string> logos, LogoCache cache)
        {
            var types = new Dictionary<string, FileTypeEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (
                string ext in Common
                    .Concat(Registry.ClassesRoot.GetSubKeyNames().Where(k => k.StartsWith(".")))
                    .Select(e => e.ToLowerInvariant())
                    .Distinct()
            )
            {
                if (Skip.Contains(ext) || ext.Length > 16)
                    continue;
                string progId = Association(ext, 20),
                    id = Association(ext, 21),
                    exe = Association(ext, 2);
                bool known = Common.Contains(ext),
                    unknown = progId == "" || progId == "Unknown";
                bool system =
                    exe.StartsWith("%")
                    || exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase);
                bool notepad = !unknown && IsNotepad(progId);
                if (notepad)
                    id = Notepad;
                else if (!unknown && IsPackaged(progId))
                    continue;
                bool hasApp = !unknown && (id.Contains("!") || (!system && File.Exists(exe)));
                if (!known && !hasApp)
                    continue;

                string key = unknown ? ext : progId;
                FileTypeEntry type;
                if (!types.TryGetValue(key, out type))
                {
                    types[key] = type = new FileTypeEntry { key = key };
                    if (hasApp)
                    {
                        string source = id.Contains("!") ? @"shell:AppsFolder\" + id : exe;
                        if (!logos.ContainsKey(source))
                        {
                            byte[] png = cache.Png(source, null);
                            if (png != null)
                                logos[source] = Convert.ToBase64String(png);
                        }
                        if (logos.ContainsKey(source))
                            type.app = source;
                    }
                }
                type.extensions.Add(ext);
            }
            return types.Values.ToList();
        }

        const string Notepad = "Microsoft.WindowsNotepad_8wekyb3d8bbwe!App";
        static readonly string PackagedTypes =
            @"SOFTWARE\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\PackageRepository\Extensions\windows.fileTypeAssociation";
        static HashSet<string> notepadTypes;

        /// <summary>Tipo de arquivo que pertence ao Bloco de Notas da Loja.</summary>
        public static bool IsNotepad(string progId)
        {
            if (!progId.StartsWith("AppX", StringComparison.OrdinalIgnoreCase))
                return false;
            if (notepadTypes == null)
            {
                var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var root = Registry.LocalMachine.OpenSubKey(PackagedTypes))
                    if (root != null)
                        foreach (string ext in root.GetSubKeyNames())
                            using (var e = root.OpenSubKey(ext))
                                foreach (string id in e.GetSubKeyNames())
                                    using (var k = e.OpenSubKey(id))
                                        if (
                                            k.GetSubKeyNames().Concat(k.GetValueNames()).Any(n => n.StartsWith("Microsoft.WindowsNotepad_"))
                                        )
                                            found.Add(id);
                notepadTypes = found;
            }
            return notepadTypes.Contains(progId);
        }

        // App da Loja registrado só no pacote: criar qualquer chave com o nome dele esconde o registro e muda o programa que abre o arquivo.
        static bool IsPackaged(string progId)
        {
            if (!progId.StartsWith("AppX", StringComparison.OrdinalIgnoreCase))
                return false;
            using (var own = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + progId + @"\Shell"))
                return own == null;
        }

        static string Association(string ext, int what)
        {
            var text = new StringBuilder(1024);
            int size = text.Capacity;
            return AssocQueryString(0, what, ext, null, text, ref size) == 0 ? text.ToString() : "";
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern int AssocQueryString(int flags, int what, string assoc, string extra, StringBuilder text, ref int size);
    }
}
