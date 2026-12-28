using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Cores do Terminal do Windows. Usa um fragmento, o jeito oficial de acrescentar cores sem editar o settings.json da pessoa.</summary>
    sealed class TerminalColors : ITerminalColors
    {
        static readonly string[] Names = { "black", "red", "green", "yellow", "blue", "purple", "cyan", "white" };
        static readonly string[] Profiles =
        {
            "{61c54bbd-c2c6-5271-96e7-009a87ff44bf}", // Windows PowerShell
            "{0caa0dad-35be-5f56-a8ff-afceeeaa6101}", // Prompt de Comando
        };
        readonly string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\Windows Terminal\Fragments\Winfy"
        );

        public void Write()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "codfy.json"), Scheme(), new UTF8Encoding(false));
        }

        public void Complete(ThemeBackup backup) { } // o fragmento é um arquivo só do Winfy: para desfazer, basta apagar

        public void Remove(ThemeBackup backup)
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }

        static string Scheme()
        {
            Func<int, string> hex = c => "#" + c.ToString("X6");
            var colors = new Dictionary<string, object>
            {
                { "name", TerminalScheme.Name },
                { "background", hex(TerminalScheme.Background) },
                { "foreground", hex(TerminalScheme.Foreground) },
                { "cursorColor", hex(TerminalScheme.Cursor) },
                { "selectionBackground", hex(TerminalScheme.Selection) },
            };
            for (int i = 0; i < Names.Length; i++)
            {
                colors[Names[i]] = hex(TerminalScheme.Ansi[i]);
                colors["bright" + char.ToUpperInvariant(Names[i][0]) + Names[i].Substring(1)] = hex(TerminalScheme.Ansi[i + 8]);
            }
            return new JavaScriptSerializer().Serialize(
                new
                {
                    profiles = Profiles.Select(id => new { updates = id, colorScheme = TerminalScheme.Name }),
                    schemes = new[] { colors },
                }
            );
        }
    }
}
