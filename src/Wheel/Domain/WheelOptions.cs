using System.Collections.Generic;
using System.Linq;

namespace Winfy.Wheel.Domain
{
    /// <summary>O que a pessoa escolheu no Winfy para as roletas.</summary>
    sealed class WheelOptions
    {
        public bool Convert,
            Tools,
            InEditors = true;
        public char Key = '\'';
        public string Shortcut = "ctrl";
        static readonly string[] Editors =
        {
            "code",
            "code - insiders",
            "cursor",
            "windsurf",
            "antigravity",
            "antigravity ide",
            "devenv",
            "idea64",
            "studio64",
            "pycharm64",
            "webstorm64",
            "rider64",
            "zed",
            "sublime_text",
        };

        public static WheelOptions Read(string text)
        {
            var v = text.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("wheel.") && l.Contains("="))
                .ToDictionary(l => l.Substring(6, l.IndexOf('=') - 6), l => l.Substring(l.IndexOf('=') + 1));
            var o = new WheelOptions
            {
                Convert = On(v, "convert"),
                Tools = On(v, "tools"),
                InEditors = On(v, "editors"),
            };
            string s;
            if (v.TryGetValue("key", out s) && s.Length == 1)
                o.Key = s[0];
            if (v.TryGetValue("shortcut", out s))
                o.Shortcut = s;
            return o;
        }

        static bool On(Dictionary<string, string> v, string name)
        {
            string s;
            return v.TryGetValue(name, out s) && s == "1";
        }

        /// <summary>Se o atalho das ferramentas vale com este programa na frente.</summary>
        public bool Allows(string program)
        {
            return InEditors || !Editors.Contains((program ?? "").ToLowerInvariant());
        }
    }
}
