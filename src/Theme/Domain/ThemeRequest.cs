using System.Collections.Generic;

namespace Winfy.Theme.Domain
{
    /// <summary>O que a tela pede para aplicar.</summary>
    public sealed class ThemeRequest
    {
        public string Wallpaper; // assinatura do papel de parede
        public string[] Palette; // 7 tons em #RRGGBB, do mais claro ao mais escuro; o 4º é a cor de destaque
        public bool LightApps,
            LightSystem,
            ColorTaskbar,
            ColorTitles,
            TaskbarLeft,
            Terminal;
        public Dictionary<string, List<KeyValuePair<int, byte[]>>> Icons; // nulo: ícones originais
        public string IconKey; // assinatura dos desenhos
        public string IconDir; // conjunto já gravado com os mesmos desenhos; dispensa Icons
        public Dictionary<string, string> Folders = new Dictionary<string, string>(); // pasta -> ícone
        public Dictionary<string, string> Shortcuts = new Dictionary<string, string>(); // atalho -> ícone
        public Dictionary<string, string> Types = new Dictionary<string, string>(); // tipo de arquivo -> ícone
        public Dictionary<StoreApp, string> StoreApps = new Dictionary<StoreApp, string>(); // app da Loja -> ícone
        public bool StartIcon; // ícone do tema no botão Iniciar
        public byte TaskbarAlpha = 255;
        public bool SolidTaskbar;
        public string Tray; // aparência da bandeja de vidro; nulo: a original
        public string BarLook; // vidro atrás dos aplicativos, igual ao da bandeja; nulo: material do Windows
        public string Notices; // aparência dos avisos de volume e brilho; nulo: os do Windows
        public string Wheels; // aparência e atalhos das roletas; nulo: desligadas
        public bool Islands; // barra dividida em ilhas
    }
}
