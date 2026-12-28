using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Application
{
    /// <summary>
    /// Aplica o tema e sabe desfazer tudo. A ordem importa: primeiro os arquivos novos, depois a cópia de segurança e só
    /// então as mudanças, para uma falha no meio nunca deixar o Windows sem volta.
    /// </summary>
    sealed class ThemeService
    {
        readonly ThemeParts parts;
        readonly bool admin;

        /// <param name="admin">Com permissão de administrador, também muda a pasta padrão e os atalhos de todos os usuários.</param>
        public ThemeService(ThemeParts parts, bool admin)
        {
            this.parts = parts;
            this.admin = admin;
            Failed = new List<string>();
        }

        /// <summary>Atalhos que a última aplicação não conseguiu alterar.</summary>
        public List<string> Failed { get; private set; }
        public Dictionary<string, string> StoredIcons
        {
            get { return parts.Sets.Stored; }
        }
        public bool Applied
        {
            get { return parts.Backups.Exists; }
        }

        public void StartWithWindows()
        {
            parts.Taskbar.StartWithWindows();
        }

        public void Apply(ThemeRequest request)
        {
            var palette = new AccentPalette(request.Palette);

            // 1. Tudo o que é arquivo novo primeiro: se falhar aqui, o Windows não foi tocado.
            string wallpaper = parts.Wallpaper.Keep(request.Wallpaper);
            parts.Icons.Begin();
            string icons = request.Icons == null ? request.IconDir : parts.Sets.Write(request.Icons, request.IconKey);
            if (icons != null)
                parts.Sets.Touch(icons);
            var pins = parts.Pins.ReadAhead(); // demora uns 2 s: lê enquanto o resto anda
            parts.Steps.Mark("arquivos gravados");

            // 2. Cópia de segurança em disco.
            var backup = parts.Backups.Load() ?? Snapshot();
            parts.Colors.Complete(backup);
            foreach (var terminal in parts.Terminals)
                terminal.Complete(backup);
            if (icons != null)
                parts.Icons.Snapshot(backup, request);
            parts.Backups.Save(backup);
            parts.Steps.Mark("cópia de segurança");

            // 3. Mudanças.
            var links = parts.Pins.Prepare(request.StoreApps.ToDictionary(p => p.Key, p => Path.Combine(icons, p.Value + ".ico")));
            parts.Wallpaper.Show(wallpaper);
            bool colors = parts.Colors.Apply(palette, request);
            parts.Steps.Mark("cores e papel de parede");
            if (icons == null)
                RestoreIcons(backup);
            else
            {
                Failed = parts.Icons.Apply(icons, request, backup, () => parts.Backups.Save(backup));
                parts.Backups.Save(backup);
            }
            foreach (var terminal in parts.Terminals)
                if (request.Terminal)
                    terminal.Write();
                else
                    terminal.Remove(backup);
            parts.Steps.Mark("ícones trocados: " + parts.Icons.Changed);
            parts.Taskbar.Apply(request, icons);
            parts.Steps.Mark("barra");
            parts.Announcer.Changed(colors, icons == null || parts.Icons.Changed > 0);
            parts.Icons.Remind();
            parts.Pins.Apply(links, pins);
            parts.Steps.Mark("menu Iniciar");

            // Depois de trocar o papel de parede, o Windows pode recalcular a cor de destaque com segundos de atraso e gravar por cima.
            if (parts.Colors.Apply(palette, request))
            {
                parts.Announcer.Changed(true, false);
                parts.Steps.Mark("cor de destaque regravada");
            }
            if (admin)
                Cleanup(); // sem permissão, a pasta padrão ainda usa os arquivos antigos
        }

        public void Restore()
        {
            var backup = parts.Backups.Load();
            if (backup == null)
                return;
            if (!admin && backup.IconValues.Any(v => v.Machine))
                throw new InvalidOperationException("Abra o Winfy como administrador para voltar ao original.");
            var pins = parts.Pins.ReadAhead();
            parts.Taskbar.TurnOff();
            parts.Pins.Restore(pins);
            parts.Steps.Mark("menu Iniciar");
            RestoreIcons(backup);
            parts.Steps.Mark("ícones");
            parts.Taskbar.Uncut();
            parts.Colors.Restore(backup);
            foreach (var terminal in parts.Terminals)
                terminal.Remove(backup);
            parts.Wallpaper.Restore(backup);
            parts.Steps.Mark("cores e papel de parede");
            parts.Announcer.Changed(true, true);
            parts.Icons.Remind();
            parts.Taskbar.Opaque();
            parts.Taskbar.StartWithWindows();
            parts.Backups.Delete(); // a próxima aplicação tira um retrato novo
            parts.Steps.Mark("fim da volta ao original");
            parts.Steps.Save();
        }

        ThemeBackup Snapshot()
        {
            var backup = new ThemeBackup();
            parts.Colors.Snapshot(backup);
            parts.Wallpaper.Snapshot(backup);
            return backup;
        }

        // Grava só no fim: se parar no meio, o arquivo ainda tem tudo e a volta pode ser repetida.
        void RestoreIcons(ThemeBackup backup)
        {
            parts.Icons.Restore(backup);
            parts.Backups.Save(backup);
        }

        // Apaga fundos e ícones de aplicações anteriores. Arquivo em uso fica para a próxima.
        void Cleanup()
        {
            try
            {
                parts.Wallpaper.Trim();
                parts.Sets.Trim();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
