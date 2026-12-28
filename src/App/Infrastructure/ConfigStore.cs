using System.IO;
using Winfy.App.Application;

namespace Winfy.App.Infrastructure
{
    /// <summary>Um arquivo para cada parte, na pasta de dados.</summary>
    sealed class ConfigStore : IConfigStore
    {
        readonly string dataDir;

        public ConfigStore(string dataDir)
        {
            this.dataDir = dataDir;
        }

        string PathOf(string name)
        {
            return Path.Combine(dataDir, name + ".json");
        }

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
