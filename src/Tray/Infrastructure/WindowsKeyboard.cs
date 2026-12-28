using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Idioma do teclado da janela em uso, com as mesmas siglas que o Windows mostra.</summary>
    sealed class WindowsKeyboard : IKeyboard
    {
        public void Read(TrayState s)
        {
            long layout = GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero)).ToInt64();
            int language = (int)(layout & 0xFFFF),
                variant = (int)(layout >> 16 & 0xFFFF);
            if (language == 0)
            {
                language = InputLanguage.DefaultInputLanguage.Culture.LCID & 0xFFFF;
                variant = language;
            }
            CultureInfo c;
            try
            {
                c = CultureInfo.GetCultureInfo(language);
            }
            catch (CultureNotFoundException)
            {
                return;
            }
            s.Language = c.ThreeLetterISOLanguageName.ToUpperInvariant();
            s.Layout =
                language == 0x416 ? (variant == 0x416 ? "PTB" : "PTB2")
                : c.Name.Length > 3 ? c.Name.Substring(c.Name.LastIndexOf('-') + 1)
                : "";
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr process);

        [DllImport("user32.dll")]
        static extern IntPtr GetKeyboardLayout(uint thread);
    }
}
