using System.IO;

namespace Winfy.App.Infrastructure
{
    /// <summary>Combinação escolhida em cada parte do Winfy, no formato da própria página.</summary>
    sealed class ConfigStore
    {
        public const string Pointer = "ponteiro",
            Windows = "windows";
        readonly string dataDir;

        public ConfigStore(string dataDir)
        {
            this.dataDir = dataDir;
        }

        string PathOf(string name)
        {
            return Path.Combine(dataDir, name + ".json");
        }

        /// <returns>Nulo se nada foi salvo ainda.</returns>
        public string Read(string name)
        {
            return File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;
        }

        public void Write(string name, string config)
        {
            File.WriteAllText(PathOf(name), config);
        }
    }
}
