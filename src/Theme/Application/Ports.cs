using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Application
{
    /// <summary>Retrato do Windows antes do tema, guardado em disco.</summary>
    interface IBackupStore
    {
        bool Exists { get; }
        ThemeBackup Load();
        void Save(ThemeBackup backup);
        void Delete();
    }

    interface IWallpaper
    {
        /// <summary>Guarda uma cópia do papel de parede e devolve o caminho dela. Não altera o Windows.</summary>
        string Keep(string key);
        void Snapshot(ThemeBackup into);
        void Show(string file);
        void Restore(ThemeBackup from);
        void Trim();
    }

    interface IThemeColors
    {
        void Snapshot(ThemeBackup into);

        /// <summary>Acrescenta ao retrato valores que versões antigas do Winfy não guardavam.</summary>
        void Complete(ThemeBackup backup);

        /// <returns>Verdadeiro se alguma cor mudou.</returns>
        bool Apply(AccentPalette palette, ThemeRequest request);
        void Restore(ThemeBackup from);
    }

    /// <summary>Desenhos do tema gravados em disco, uma pasta por conjunto.</summary>
    interface IIconSets
    {
        /// <summary>Conjuntos já gravados: assinatura e pasta.</summary>
        Dictionary<string, string> Stored { get; }
        string Write(Dictionary<string, List<KeyValuePair<int, byte[]>>> icons, string key);
        void Touch(string dir);
        void Trim();
    }

    /// <summary>Ícones em uso no Windows: pastas, lixeira, atalhos, tipos de arquivo e lugares do Explorador.</summary>
    interface IIcons
    {
        /// <summary>Quantos itens mudaram desde a última chamada de Begin.</summary>
        int Changed { get; }
        void Begin();
        void Snapshot(ThemeBackup into, ThemeRequest request);

        /// <param name="save">Grava o retrato; é chamado antes da primeira mudança em pastas novas.</param>
        /// <returns>Atalhos que não puderam ser alterados.</returns>
        List<string> Apply(string dir, ThemeRequest request, ThemeBackup backup, Action save);
        void Restore(ThemeBackup backup);

        /// <summary>
        /// Avisa de novo os atalhos trocados. O primeiro aviso sai antes de o Explorer refazer o cache de ícones,
        /// e a barra de tarefas pode ficar com o desenho antigo.
        /// </summary>
        void Remind();
    }

    /// <summary>Itens fixados do menu Iniciar.</summary>
    interface IStartPins
    {
        /// <summary>Começa a ler os itens fixados em segundo plano.</summary>
        Task<string> ReadAhead();

        /// <returns>Identidade do app e nome do atalho criado para ele.</returns>
        Dictionary<string, string> Prepare(Dictionary<StoreApp, string> icons);
        void Apply(Dictionary<string, string> links, Task<string> pinned);
        void Restore(Task<string> pinned);
    }

    /// <summary>Cores do texto e do fundo em um tipo de janela de texto.</summary>
    interface ITerminalColors
    {
        /// <summary>Acrescenta ao retrato o que vai ser trocado e ainda não está nele.</summary>
        void Complete(ThemeBackup backup);
        void Write();
        void Remove(ThemeBackup backup);
    }

    /// <summary>Opções da barra de tarefas, lidas pelo processo que cuida dela.</summary>
    interface ITaskbarOptions
    {
        /// <param name="iconDir">Ícones do tema, ou nulo com os originais.</param>
        void Apply(ThemeRequest request, string iconDir);
        void TurnOff();

        /// <summary>Tira o recorte das ilhas, se havia, depois que o processo da barra largou a barra.</summary>
        void Uncut();
        void Opaque();
        void StartWithWindows();
    }

    interface IAnnouncer
    {
        void Changed(bool colors, bool icons);
    }

    /// <summary>Anota quanto cada etapa demorou.</summary>
    interface IStepLog
    {
        void Mark(string step);
        void Save();
    }

    /// <summary>Programas, tipos de arquivo e itens da área de trabalho deste computador.</summary>
    interface IComputer
    {
        Catalog ReadCatalog();
        object ReadDesktop(Catalog catalog);
    }

    /// <summary>As partes do Windows que o tema altera.</summary>
    sealed class ThemeParts
    {
        public IBackupStore Backups;
        public IWallpaper Wallpaper;
        public IThemeColors Colors;
        public IIconSets Sets;
        public IIcons Icons;
        public IStartPins Pins;
        public ITerminalColors[] Terminals;
        public ITaskbarOptions Taskbar;
        public IAnnouncer Announcer;
        public IStepLog Steps;
    }
}
