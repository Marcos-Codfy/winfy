using System;
using System.Linq;
using Microsoft.Win32;
using Winfy.Theme.Domain;
using Winfy.Theme.Infrastructure;
using Winfy.Tray.Domain;

namespace Winfy.Tests
{
    /// <summary>Cores do CMD. Usa uma chave de teste no registro, apagada no fim; a do console de verdade não é tocada.</summary>
    static class ConsoleTests
    {
        const string Key = @"Software\WinfyTeste";
        const string Shell = Key + @"\PowerShell";

        public static void Run(Action<string, bool> check)
        {
            var c = TerminalScheme.Console();
            check("console troca a ordem dos bytes", c["ColorTable00"] == 0x240912 && c["CursorColor"] == 0x006BFF);
            check(
                "console tem azul na posição 1 e vermelho na 4",
                c["ColorTable01"] == 0xFF8C6C
                    && c["ColorTable04"] == 0x6D4DFF
                    && c["ColorTable11"] == 0xD4F500
                    && c["ColorTable14"] == 0x00FFCC
            );
            check(
                "toda cor de texto se lê sobre o fundo",
                TerminalScheme.Ansi.Skip(1).All(x => Contrast.Ratio(x, TerminalScheme.Background) >= 4.5)
            );

            Registry.CurrentUser.DeleteSubKeyTree(Key, false);
            try
            {
                Set(Key, "FaceName", "Consolas");
                Set(Key, "ScreenColors", 0x0A);
                Set(Shell, "ScreenColors", 0x56);
                Set(Shell, "colortable05", 0x562401);
                Set(Key + @"\Git", "FontSize", 14);
                var console = new ConsoleColors(Key);
                var backup = new ThemeBackup();
                console.Complete(backup);
                int kept = backup.Values.Count;
                console.Write();
                check("troca as cores gerais", c.All(v => Equals(Get(Key, v.Key), v.Value)));
                check(
                    "troca só as cores que o programa já tinha",
                    Equals(Get(Shell, "ScreenColors"), 7)
                        && Equals(Get(Shell, "ColorTable05"), c["ColorTable05"])
                        && Get(Shell, "ColorTable06") == null
                        && Count(Key + @"\Git") == 1
                );
                console.Complete(backup);
                check("o retrato não guarda as cores do tema", backup.Values.Count == kept);
                Set(Key, "PopupColors", 0x1F);
                console.Remove(backup);
                check(
                    "volta às cores de antes e apaga as que não existiam",
                    Equals(Get(Key, "ScreenColors"), 0x0A)
                        && Get(Key, "ColorTable00") == null
                        && Equals(Get(Shell, "ScreenColors"), 0x56)
                        && Equals(Get(Shell, "ColorTable05"), 0x562401)
                        && Equals(Get(Key, "FaceName"), "Consolas")
                );
                check("cor escolhida pela pessoa depois do tema fica", Equals(Get(Key, "PopupColors"), 0x1F));
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKeyTree(Key, false);
            }
        }

        static void Set(string key, string name, object value)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(key))
                k.SetValue(name, value);
        }

        static object Get(string key, string name)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(key))
                return k.GetValue(name);
        }

        static int Count(string key)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(key))
                return k.ValueCount;
        }
    }
}
