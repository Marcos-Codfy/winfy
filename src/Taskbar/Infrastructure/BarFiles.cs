using System;
using System.IO;
using System.Linq;
using Winfy.Bar;
using Winfy.Notice;
using Winfy.Tray;
using Winfy.Wheel;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>
    /// Arquivos que ligam cada opção da barra. O Winfy grava, e o processo da barra confere uma vez por segundo.
    /// Sem o arquivo, a opção está desligada.
    /// </summary>
    sealed class BarFiles
    {
        public readonly string StartIcon,
            Islands,
            Alpha,
            Tray,
            Apps,
            Notices,
            Wheels;

        public BarFiles(string dataDir)
        {
            StartIcon = Path.Combine(dataDir, "iniciar.png");
            Islands = Path.Combine(dataDir, "ilhas.txt");
            Alpha = Path.Combine(dataDir, "barra.txt");
            Tray = TrayModule.File(dataDir);
            Apps = BarGlassHost.File(dataDir);
            Notices = NoticeModule.File(dataDir);
            Wheels = WheelModule.File(dataDir);
        }

        /// <summary>Alguma opção depende do processo da barra.</summary>
        public bool Needed
        {
            get { return NeededWith(File.Exists, TaskbarGlass.AlphaIn(Alpha)); }
        }

        public bool NeededWith(Func<string, bool> exists, byte alpha)
        {
            return alpha < 255 || new[] { StartIcon, Islands, Notices, Wheels }.Any(exists);
        }
    }
}
