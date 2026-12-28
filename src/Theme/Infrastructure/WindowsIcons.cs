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
        readonly IStepLog steps;
        int folderChanges;

        public WindowsIcons(ShortcutIcons shortcuts, IStepLog steps)
        {
            this.shortcuts = shortcuts;
            this.steps = steps;
        }

        public int Changed
        {
            get { return folderChanges + shortcuts.Changed; }
        }

        public void Begin()
        {
            folderChanges = shortcuts.Changed = 0;
        }

        public void Snapshot(ThemeBackup into, ThemeRequest r)
        {
            folders.Snapshot(into);
            shortcuts.Snapshot(into, r.Shortcuts.Keys, r.Types.Keys);
        }

        public List<string> Apply(string dir, ThemeRequest r, ThemeBackup backup, Action save)
        {
            folderChanges += folders.Apply(dir, r.Folders, backup, save);
            steps.Mark("pastas");
            var failed = shortcuts.Apply(dir, r.Shortcuts, r.Types);
            shortcuts.Restore(backup, dir); // o que ficou de fora desta vez volta ao original
            return failed;
        }

        public void Restore(ThemeBackup backup)
        {
            shortcuts.Restore(backup, null);
            folders.Restore(backup);
        }
    }
}
