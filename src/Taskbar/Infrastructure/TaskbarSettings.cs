using System;
using Microsoft.Win32;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>Escolhas da pessoa sobre a barra nas Configurações do Windows.</summary>
    static class TaskbarSettings
    {
        const string CurrentVersion = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\";

        public static bool Centered
        {
            get { return Is(@"Explorer\Advanced", "TaskbarAl", 1); }
        }
        public static bool Light
        {
            get { return Is(@"Themes\Personalize", "SystemUsesLightTheme", 0); }
        }

        static bool Is(string key, string name, int normal)
        {
            return Convert.ToInt32(Registry.GetValue(CurrentVersion + key, name, normal) ?? normal) == 1;
        }
    }
}
