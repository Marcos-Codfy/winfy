using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Winfy.Tests
{
    /// <summary>As camadas só dependem de dentro para fora: lê o código e recusa uma referência no sentido errado.</summary>
    static class LayerTests
    {
        static readonly string[][] Forbidden =
        {
            new[]
            {
                "Domain",
                @"using Winfy\..*(Application|Infrastructure|Presentation)|DllImport|Microsoft\.Win32|\b(File|Directory)\.[A-Z]",
            },
            new[] { "Application", @"using Winfy\..*(Infrastructure|Presentation)|DllImport|Microsoft\.Win32" },
            new[] { "Infrastructure", @"using Winfy\..*Presentation" },
            new[] { "Presentation", @"using Winfy\..*Infrastructure|Microsoft\.Win32" },
        };

        public static void Run(Action<string, bool> check, string source)
        {
            foreach (var rule in Forbidden)
            {
                var files = Directory
                    .GetDirectories(source)
                    .Select(subject => Path.Combine(subject, rule[0]))
                    .Where(Directory.Exists)
                    .SelectMany(layer => Directory.GetFiles(layer, "*.cs", SearchOption.AllDirectories))
                    .ToArray();
                var wrong = files.Where(f => Regex.IsMatch(File.ReadAllText(f), rule[1])).Select(Path.GetFileName).ToArray();
                check("camada " + rule[0] + " respeitada " + string.Join(", ", wrong), files.Length > 0 && wrong.Length == 0);
            }
        }
    }
}
