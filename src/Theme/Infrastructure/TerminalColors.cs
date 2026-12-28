using System;
using System.IO;
using System.Text;
using Winfy.Theme.Application;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Cores do Terminal do Windows. Usa um fragmento, o jeito oficial de acrescentar cores sem editar o settings.json da pessoa.</summary>
    sealed class TerminalColors : ITerminalColors
    {
        readonly string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\Windows Terminal\Fragments\Winfy"
        );

        public void Write()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "codfy.json"), Scheme, new UTF8Encoding(false));
        }

        public void Remove()
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }

        const string Scheme =
            @"{
  ""profiles"": [
    { ""updates"": ""{61c54bbd-c2c6-5271-96e7-009a87ff44bf}"", ""colorScheme"": ""Codfy"" },
    { ""updates"": ""{0caa0dad-35be-5f56-a8ff-afceeeaa6101}"", ""colorScheme"": ""Codfy"" }
  ],
  ""schemes"": [ {
    ""name"": ""Codfy"", ""background"": ""#120924"", ""foreground"": ""#F4F3EF"", ""cursorColor"": ""#FF6B00"", ""selectionBackground"": ""#7B2CBF"",
    ""black"": ""#1B0D36"", ""red"": ""#FF4D6D"", ""green"": ""#7BD88F"", ""yellow"": ""#FFB057"", ""blue"": ""#6C8CFF"", ""purple"": ""#B07BE6"", ""cyan"": ""#00C9AE"", ""white"": ""#D9D4E3"",
    ""brightBlack"": ""#8A7FA3"", ""brightRed"": ""#FF7A92"", ""brightGreen"": ""#A9F0B8"", ""brightYellow"": ""#CCFF00"", ""brightBlue"": ""#93AAFF"", ""brightPurple"": ""#CFA5F7"", ""brightCyan"": ""#00F5D4"", ""brightWhite"": ""#FFFFFF""
  } ]
}";
    }
}
