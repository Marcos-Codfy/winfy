using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Programas e itens deste computador, com os logos de antes do tema.</summary>
    sealed class WindowsComputer : IComputer
    {
        readonly string dataDir;
        readonly IBackupStore backups;
        readonly ShortcutIcons shortcuts;
        readonly IStepLog steps;

        public WindowsComputer(string dataDir, IBackupStore backups, ShortcutIcons shortcuts, IStepLog steps)
        {
            this.dataDir = dataDir;
            this.backups = backups;
            this.shortcuts = shortcuts;
            this.steps = steps;
        }

        public Catalog ReadCatalog()
        {
            var backup = backups.Load();
            return new AppCatalog(new LogoCache(dataDir), steps).Read(file => shortcuts.Original(backup, file));
        }

        public object ReadDesktop(Catalog catalog)
        {
            return DesktopItems.Read(catalog);
        }
    }
}
