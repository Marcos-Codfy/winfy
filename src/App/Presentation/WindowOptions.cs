using System.Drawing;

namespace Winfy.App.Presentation
{
    /// <summary>Como a janela foi aberta: normal, para aplicar e fechar, ou para gravar uma imagem de uma seção.</summary>
    sealed class WindowOptions
    {
        /// <summary>Seção aberta sozinha; nulo na abertura normal.</summary>
        public readonly string Page;

        /// <summary>Arquivo da imagem; nulo quando não é uma captura.</summary>
        public readonly string ShotFile;

        /// <summary>Tamanho pedido para a imagem, ou vazio.</summary>
        public readonly Size Size;

        public WindowOptions(string[] args)
        {
            if (args.Length == 2 && args[0] == "--aplicar")
                Page = args[1];
            if (args.Length < 3 || args[0] != "--tela")
                return;
            Page = args[1];
            ShotFile = args[2];
            if (args.Length == 5)
                Size = new Size(int.Parse(args[3]), int.Parse(args[4]));
        }

        public bool Automatic
        {
            get { return Page != null; }
        }

        /// <summary>Aplica a combinação salva e fecha.</summary>
        public bool Apply
        {
            get { return Page != null && ShotFile == null; }
        }
        public string Hash
        {
            get { return Page == null ? "" : "#" + Page; }
        }
    }
}
