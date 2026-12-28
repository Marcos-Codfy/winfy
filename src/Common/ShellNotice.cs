using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Winfy.Common
{
    /// <summary>Avisa o Windows e as janelas abertas do que mudou.</summary>
    static class ShellNotice
    {
        /// <summary>Avisa as janelas de que cores, modo claro/escuro e barra de tarefas mudaram.</summary>
        public static void Theme()
        {
            // Janela travada é ignorada, para não prender o aplicativo.
            IntPtr result;
            SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 0x0002, 100, out result);
            foreach (string bar in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }) // monitor principal e os demais
                SendMessageTimeout(FindWindow(bar, null), 0x001A, IntPtr.Zero, "TraySettings", 0x0002, 1000, out result);
        }

        /// <summary>Avisa que uma regra do Windows mudou.</summary>
        public static void Policy()
        {
            IntPtr result;
            SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "Policy", 0x0002, 1000, out result);
        }

        public static void Icons()
        {
            SHChangeNotify(0x08000000, 0x1000, IntPtr.Zero, IntPtr.Zero); // SHCNE_ASSOCCHANGED, esperando o Explorer receber
            // Ferramenta do Windows que manda o Explorer reler os ícones do sistema, como o da pasta padrão.
            string tool = Path.Combine(Environment.SystemDirectory, "ie4uinit.exe");
            if (!File.Exists(tool))
                return;
            using (var p = Process.Start(new ProcessStartInfo(tool, "-show") { UseShellExecute = false, CreateNoWindow = true }))
                p.WaitForExit(10000);
        }

        public static void Item(string path)
        {
            IntPtr p = Marshal.StringToHGlobalUni(path);
            try
            {
                SHChangeNotify(0x00002000, 0x0005, p, IntPtr.Zero);
            } // SHCNE_UPDATEITEM, SHCNF_PATHW
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(
            IntPtr window,
            uint message,
            IntPtr w,
            string l,
            uint flags,
            uint timeout,
            out IntPtr result
        );

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);

        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int evt, uint flags, IntPtr a, IntPtr b);
    }
}
