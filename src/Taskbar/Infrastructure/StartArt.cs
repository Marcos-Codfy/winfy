using System;
using System.Drawing;
using System.IO;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Ícone do tema para o botão Iniciar, relido quando o arquivo muda.</summary>
    sealed class StartArt
    {
        readonly string file;
        DateTime loaded;

        public StartArt(string file)
        {
            this.file = file;
        }

        /// <summary>Nulo quando o botão fica com o ícone do Windows.</summary>
        public Bitmap Image { get; private set; }

        public void Refresh()
        {
            if (!File.Exists(file))
            {
                Image = null;
                loaded = DateTime.MinValue;
                return;
            }
            var time = File.GetLastWriteTimeUtc(file);
            if (time == loaded)
                return;
            try
            {
                using (var ms = new MemoryStream(File.ReadAllBytes(file)))
                using (var source = System.Drawing.Image.FromStream(ms))
                    Image = new Bitmap(source);
                loaded = time;
            }
            catch (IOException) { } // ainda sendo gravado: tenta na próxima volta
        }
    }
}
