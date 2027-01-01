using System;
using System.Drawing;
using System.IO;
using Winfy.Common;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Ícone do tema para o botão Iniciar, relido quando o arquivo muda.</summary>
    sealed class StartArt
    {
        readonly string file;
        readonly WatchedFolder folder;
        DateTime loaded;

        public StartArt(string file, WatchedFolder folder)
        {
            this.folder = folder;
            this.file = file;
        }

        /// <summary>Nulo quando o botão fica com o ícone do Windows.</summary>
        public Bitmap Image { get; private set; }

        public void Refresh()
        {
            var time = folder.Written(file);
            if (time == loaded)
                return;
            if (time == DateTime.MinValue)
            {
                Image = null;
                loaded = time;
                return;
            }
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
