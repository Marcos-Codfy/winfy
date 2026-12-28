using System;
using System.Collections.Generic;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Todos os ícones que o tema troca: pastas, Lixeira, atalhos, tipos de arquivo e lugares do Explorador.</summary>
    sealed class WindowsIcons : IIcons
    {
        readonly FolderIcons folders = new FolderIcons();
        readonly ShortcutIcons shortcuts;
        readonly RegistryIcons registry;
        readonly IStepLog steps;
        int folderChanges;

        public WindowsIcons(ShortcutIcons shortcuts, RegistryIcons registry, IStepLog steps)
        {
            this.shortcuts = shortcuts;
            this.registry = registry;
            this.steps = steps;
        }

        public int Changed
        {
            get { return folderChanges + shortcuts.Changed + registry.Changed; }
        }

        public void Begin()
        {
            folderChanges = shortcuts.Changed = registry.Changed = 0;
        }

        public void Snapshot(ThemeBackup into, ThemeRequest r)
        {
            folders.Snapshot(into);
            shortcuts.Snapshot(into, r.Shortcuts.Keys);
            registry.Snapshot(into, r.Types.Keys);
        }

        public List<string> Apply(string dir, ThemeRequest r, ThemeBackup backup, Action save)
        {
            folderChanges += folders.Apply(dir, r.Folders, backup, save);
            steps.Mark("pastas");
            var failed = shortcuts.Apply(dir, r.Shortcuts);
            steps.Mark("atalhos trocados");
            registry.Apply(dir, r.Types);
            shortcuts.Restore(backup, dir); // o que ficou de fora desta vez volta ao original
            registry.Restore(backup, dir);
            return failed;
        }

        public void Restore(ThemeBackup backup)
        {
            shortcuts.Restore(backup, null);
            registry.Restore(backup, null);
            folders.Restore(backup);
        }

        public void Remind()
        {
            shortcuts.Remind();
        }
    }
}
