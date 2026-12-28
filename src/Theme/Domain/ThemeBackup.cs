using System.Collections.Generic;

namespace Winfy.Theme.Domain
{
    /// <summary>Um valor do registro como estava antes do tema.</summary>
    public sealed class SavedValue
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; } // nulo: o valor não existia
        public string Data { get; set; }
        public bool Machine { get; set; } // HKLM em vez de HKCU
        public string Missing { get; set; } // primeira chave do caminho que não existia
    }

    /// <summary>Uma pasta e o desktop.ini que ela tinha.</summary>
    public sealed class SavedFolder
    {
        public string Path { get; set; }
        public string Ini { get; set; } // base64; nulo: não havia desktop.ini
        public int Attributes { get; set; }
        public int IniAttributes { get; set; }
    }

    /// <summary>Um atalho e a cópia dele feita antes da troca.</summary>
    public sealed class SavedShortcut
    {
        public string Path { get; set; }
        public string Copy { get; set; }
    }

    /// <summary>Retrato do Windows antes do tema. É gravado em disco antes de qualquer mudança.</summary>
    public sealed class ThemeBackup
    {
        public List<SavedValue> Values { get; set; }
        public List<SavedValue> IconValues { get; set; } // ícones de tipos de arquivo e da pasta padrão
        public List<SavedShortcut> Shortcuts { get; set; }
        public List<SavedFolder> Folders { get; set; }
        public Dictionary<string, string> Wallpapers { get; set; } // monitor -> arquivo
        public Dictionary<string, string> WallpaperCopies { get; set; } // arquivo -> cópia de segurança
        public int Position { get; set; }

        public ThemeBackup()
        {
            Values = new List<SavedValue>();
            IconValues = new List<SavedValue>();
            Shortcuts = new List<SavedShortcut>();
            Folders = new List<SavedFolder>();
            Wallpapers = new Dictionary<string, string>();
            WallpaperCopies = new Dictionary<string, string>();
        }
    }
}
