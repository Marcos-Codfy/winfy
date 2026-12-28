using System.Linq;
using Microsoft.Win32;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Cores, modo claro ou escuro, transparência e alinhamento da barra, no registro do usuário.</summary>
    sealed class WindowsColors : IThemeColors
    {
        const string Dwm = @"Software\Microsoft\Windows\DWM";
        const string Accent = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
        const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        static readonly string[][] Values =
        {
            new[] { Dwm, "AccentColor" },
            new[] { Dwm, "ColorizationColor" },
            new[] { Dwm, "ColorizationAfterglow" },
            new[] { Dwm, "ColorPrevalence" },
            new[] { Accent, "AccentPalette" },
            new[] { Accent, "StartColorMenu" },
            new[] { Accent, "AccentColorMenu" },
            new[] { Personalize, "ColorPrevalence" },
            new[] { Personalize, "AppsUseLightTheme" },
            new[] { Personalize, "SystemUsesLightTheme" },
            new[] { Advanced, "TaskbarAl" },
        };
        static readonly string[][] Later =
        {
            new[] { Personalize, "EnableTransparency" },
            new[] { TaskbarOptions.Run, TaskbarOptions.RunName },
        };

        public void Snapshot(ThemeBackup into)
        {
            foreach (var v in Values)
                into.Values.Add(RegistryValues.Read(v[0], v[1]));
        }

        public void Complete(ThemeBackup backup)
        {
            foreach (var v in Later)
                if (!backup.Values.Any(b => b.Key == v[0] && b.Name == v[1]))
                    backup.Values.Add(RegistryValues.Read(v[0], v[1]));
        }

        public bool Apply(AccentPalette palette, ThemeRequest r)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Accent))
                k.SetValue("AccentPalette", palette.Bytes, RegistryValueKind.Binary);
            bool changed = false;
            changed |= RegistryValues.Put(Accent, "AccentColorMenu", palette.Accent);
            changed |= RegistryValues.Put(Accent, "StartColorMenu", palette.StartMenu);
            changed |= RegistryValues.Put(Dwm, "AccentColor", palette.Accent);
            changed |= RegistryValues.Put(Dwm, "ColorizationColor", palette.Border);
            changed |= RegistryValues.Put(Dwm, "ColorizationAfterglow", palette.Border);
            changed |= RegistryValues.Put(Dwm, "ColorPrevalence", r.ColorTitles ? 1 : 0);
            changed |= RegistryValues.Put(Personalize, "ColorPrevalence", r.ColorTaskbar ? 1 : 0);
            changed |= RegistryValues.Put(Personalize, "AppsUseLightTheme", r.LightApps ? 1 : 0);
            changed |= RegistryValues.Put(Personalize, "SystemUsesLightTheme", r.LightSystem ? 1 : 0);
            changed |= RegistryValues.Put(Personalize, "EnableTransparency", r.SolidTaskbar ? 0 : 1);
            changed |= RegistryValues.Put(Advanced, "TaskbarAl", r.TaskbarLeft ? 0 : 1);
            return changed;
        }

        public void Restore(ThemeBackup from)
        {
            foreach (var v in from.Values)
                RegistryValues.Write(v);
        }
    }
}
