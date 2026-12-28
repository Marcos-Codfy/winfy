using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Valor do registro que define o ícone de um lugar do Explorador.</summary>
    public sealed class PlaceIcon
    {
        public string Key,
            Name = "",
            Icon;
        public bool Machine; // pede administrador
    }

    /// <summary>Lugares fixos do Explorador: barra lateral, discos e pastas pessoais.</summary>
    static class SystemPlaces
    {
        const string Classes = @"Software\Classes\CLSID\";
        const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer\";

        static readonly string[][] Items =
        {
            new[] { Classes, "{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "lugar-inicio" },
            new[] { Classes, "{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "lugar-galeria" },
            new[] { Classes, "{B2B4A4D1-2754-4140-A2EB-9A76D9D7CDC6}", "lugar-linux" },
            new[] { Classes, "{26EE0668-A00A-44D7-9371-BEB064C98683}", "lugar-painel" },
            new[] { Explorer + @"CLSID\", "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "lugar-computador" },
            new[] { Explorer + @"CLSID\", "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", "lugar-rede" },
            new[] { Explorer + @"CLSID\", "{59031a47-3f72-44a7-89c5-5595fe6b30ee}", "lugar-usuario" },
            // As pastas pessoais como itens de Este Computador e da barra lateral.
            new[] { Classes, "{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}", "lugar-desktop" },
            new[] { Classes, "{d3162b92-9365-467a-956b-92703aca08af}", "lugar-documentos" },
            new[] { Classes, "{088e3905-0323-4b02-9826-5d99428e115f}", "lugar-downloads" },
            new[] { Classes, "{24ad3ad4-a569-4530-98e1-ab02f9417aa8}", "lugar-imagens" },
            new[] { Classes, "{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}", "lugar-musicas" },
            new[] { Classes, "{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}", "lugar-videos" },
            new[] { Classes, "{374DE290-123F-4565-9164-39C4925E467B}", "lugar-downloads" },
            new[] { Classes, "{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}", "lugar-documentos" },
            new[] { Classes, "{3ADD1653-EB32-4cb0-BBD7-DFA0ABB5ACCA}", "lugar-imagens" },
            new[] { Classes, "{1CF1260C-4DD0-4ebb-811F-33C572699FDE}", "lugar-musicas" },
            new[] { Classes, "{A0953C92-50DC-43bf-BE83-3742FED03C9C}", "lugar-videos" },
        };

        static readonly string[][] KnownFolders =
        {
            new[] { "B4BFCC3A-DB2C-424C-B029-7FE99A87C641", "lugar-desktop" },
            new[] { "FDD39AD0-238F-46AF-ADB4-6C85480369C7", "lugar-documentos" },
            new[] { "374DE290-123F-4565-9164-39C4925E467B", "lugar-downloads" },
            new[] { "33E28130-4E1E-4676-835A-98395C3BC3BB", "lugar-imagens" },
            new[] { "4BD8D571-6D19-48D3-BE97-422220080E43", "lugar-musicas" },
            new[] { "18989B1D-99B5-455B-841C-AB7C74E4DDFC", "lugar-videos" },
            new[] { "56784854-C6CB-462B-8169-88E350ACB882", "lugar-contatos" },
            new[] { "1777F761-68AD-4D8A-87BD-30B759FA33DD", "lugar-favoritos" },
            new[] { "BFB9D5E0-C6A9-404C-B2B2-AE6DB6AF4968", "lugar-links" },
            new[] { "4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4", "lugar-jogos" },
            new[] { "7D1D3A04-DEBB-4115-95CF-2F29DA2920DA", "lugar-buscas" },
        };

        // O Windows 11 descreve as pastas pessoais duas vezes: a pasta e a versão "local" dela.
        static readonly string[][] LocalFolders =
        {
            new[] { "754AC886-DF64-4CBA-86B5-F7FBF4FBCEF5", "lugar-desktop" },
            new[] { "f42ee2d3-909f-4907-8871-4c22fc0bf756", "lugar-documentos" },
            new[] { "7d83ee9b-2244-4e70-b1f5-5393042af1e4", "lugar-downloads" },
            new[] { "0ddd015d-b06c-45d5-8c4c-f59713854639", "lugar-imagens" },
            new[] { "a0c69a99-21c8-4671-8703-7934162fcf1d", "lugar-musicas" },
            new[] { "35286a68-3c57-41a1-bbb1-0eae73d76c95", "lugar-videos" },
        };

        public static List<PlaceIcon> Registry(bool machine)
        {
            var list = new List<PlaceIcon>();
            foreach (var i in Items)
                list.Add(new PlaceIcon { Key = i[0] + i[1] + @"\DefaultIcon", Icon = i[2] });
            if (!machine)
                return list;
            foreach (var d in DriveInfo.GetDrives())
                if (d.DriveType == DriveType.Fixed)
                    list.Add(
                        new PlaceIcon
                        {
                            Key = Explorer + @"DriveIcons\" + d.Name[0] + @"\DefaultIcon",
                            Icon = "lugar-disco",
                            Machine = true,
                        }
                    );
            foreach (var f in KnownFolders.Concat(LocalFolders))
            {
                string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FolderDescriptions\{" + f[0] + "}";
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(key))
                    if (k != null)
                        list.Add(
                            new PlaceIcon
                            {
                                Key = key,
                                Name = "Icon",
                                Icon = f[1],
                                Machine = true,
                            }
                        );
            }
            return list;
        }

        /// <summary>Pastas pessoais que existem neste computador e o ícone de cada uma.</summary>
        public static Dictionary<string, string> Folders()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in KnownFolders)
            {
                IntPtr text;
                if (SHGetKnownFolderPath(new Guid(f[0]), 0, IntPtr.Zero, out text) == 0)
                {
                    string path = Marshal.PtrToStringUni(text);
                    if (Directory.Exists(path))
                        map[path] = f[1];
                }
                Marshal.FreeCoTaskMem(text);
            }
            return map;
        }

        [DllImport("shell32.dll")]
        static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
    }
}
