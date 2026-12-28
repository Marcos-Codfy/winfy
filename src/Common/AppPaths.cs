using System.Windows.Forms;

namespace Winfy.Common
{
    /// <summary>Onde o Winfy está neste computador.</summary>
    static class AppPaths
    {
        public static string Program
        {
            get { return Application.ExecutablePath; }
        }
        public static string Folder
        {
            get { return Application.StartupPath; }
        }
    }
}
