using System.IO;
using System.Web.Script.Serialization;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Retrato em JSON. A troca do arquivo é de uma vez, para ele nunca ficar pela metade.</summary>
    sealed class BackupFile : IBackupStore
    {
        readonly string file;

        public BackupFile(string dataDir)
        {
            file = Path.Combine(dataDir, "windows_original.json");
        }

        static JavaScriptSerializer Json
        {
            get { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }; }
        }

        public bool Exists
        {
            get { return File.Exists(file); }
        }

        public ThemeBackup Load()
        {
            return Exists ? Json.Deserialize<ThemeBackup>(File.ReadAllText(file)) : null;
        }

        public void Save(ThemeBackup backup)
        {
            string temp = file + ".novo";
            File.WriteAllText(temp, Json.Serialize(backup));
            if (Exists)
                File.Replace(temp, file, null);
            else
                File.Move(temp, file);
        }

        public void Delete()
        {
            File.Delete(file);
        }
    }
}
