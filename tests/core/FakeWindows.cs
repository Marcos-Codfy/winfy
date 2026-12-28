using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Tests
{
    /// <summary>Windows de mentira: anota a ordem do que foi pedido e pode falhar em uma etapa.</summary>
    sealed class FakeWindows
        : IBackupStore,
            IWallpaper,
            IThemeColors,
            IIconSets,
            IIcons,
            IStartPins,
            ITerminalColors,
            ITaskbarOptions,
            IAnnouncer,
            IStepLog
    {
        public readonly List<string> Log = new List<string>();
        public string FailAt;
        public bool ColorsDrift; // o Windows regrava a cor de destaque depois da troca do papel de parede
        public ThemeBackup Saved;
        public string Color = "azul do Windows",
            Console = "preto do Windows";
        int colorPasses;

        void Do(string step)
        {
            Log.Add(step);
            if (step == FailAt)
                throw new InvalidOperationException("falha simulada em " + step);
        }

        public int At(string step)
        {
            return Log.IndexOf(step);
        }

        public ThemeParts Parts
        {
            get
            {
                return new ThemeParts
                {
                    Backups = this,
                    Wallpaper = this,
                    Colors = this,
                    Sets = this,
                    Icons = this,
                    Pins = this,
                    Terminals = new ITerminalColors[] { this },
                    Taskbar = this,
                    Announcer = this,
                    Steps = this,
                };
            }
        }

        bool IBackupStore.Exists
        {
            get { return Saved != null; }
        }

        ThemeBackup IBackupStore.Load()
        {
            return Saved;
        }

        void IBackupStore.Save(ThemeBackup backup)
        {
            Do("retrato");
            Saved = backup;
        }

        void IBackupStore.Delete()
        {
            Do("apaga retrato");
            Saved = null;
        }

        string IWallpaper.Keep(string key)
        {
            Do("guarda fundo");
            return key + ".png";
        }

        void IWallpaper.Snapshot(ThemeBackup into)
        {
            into.Wallpapers["monitor"] = "antes.png";
        }

        void IWallpaper.Show(string file)
        {
            Do("fundo");
        }

        void IWallpaper.Restore(ThemeBackup from)
        {
            Do("fundo de antes");
        }

        void IWallpaper.Trim()
        {
            Do("limpa fundos");
        }

        void IThemeColors.Snapshot(ThemeBackup into)
        {
            into.Values.Add(new SavedValue { Key = "cor", Data = Color });
        }

        void IThemeColors.Complete(ThemeBackup backup) { }

        bool IThemeColors.Apply(AccentPalette palette, ThemeRequest request)
        {
            Do("cores");
            Color = "tema";
            return ++colorPasses == 1 || ColorsDrift;
        }

        void IThemeColors.Restore(ThemeBackup from)
        {
            Do("cores de antes");
            Color = from.Values[0].Data;
        }

        Dictionary<string, string> IIconSets.Stored
        {
            get { return new Dictionary<string, string>(); }
        }

        string IIconSets.Write(Dictionary<string, List<KeyValuePair<int, byte[]>>> icons, string key)
        {
            Do("grava icones");
            return "pasta";
        }

        void IIconSets.Touch(string dir) { }

        void IIconSets.Trim() { }

        int IIcons.Changed
        {
            get { return 1; }
        }

        void IIcons.Begin() { }

        void IIcons.Snapshot(ThemeBackup into, ThemeRequest request) { }

        List<string> IIcons.Apply(string dir, ThemeRequest request, ThemeBackup backup, Action save)
        {
            Do("icones");
            return new List<string> { "protegido.lnk" };
        }

        void IIcons.Remind()
        {
            Do("lembra os atalhos");
        }

        void IIcons.Restore(ThemeBackup backup)
        {
            Do("icones de antes");
        }

        Task<string> IStartPins.ReadAhead()
        {
            return Task.FromResult("{}");
        }

        Dictionary<string, string> IStartPins.Prepare(Dictionary<StoreApp, string> icons)
        {
            Do("atalhos do menu");
            return new Dictionary<string, string>();
        }

        void IStartPins.Apply(Dictionary<string, string> links, Task<string> pinned)
        {
            Do("menu");
        }

        void IStartPins.Restore(Task<string> pinned)
        {
            Do("menu de antes");
        }

        void ITerminalColors.Write()
        {
            Do("terminal");
            Console = "tema";
        }

        void ITerminalColors.Complete(ThemeBackup backup)
        {
            if (!backup.Values.Exists(v => v.Key == "console"))
                backup.Values.Add(new SavedValue { Key = "console", Data = Console });
        }

        void ITerminalColors.Remove(ThemeBackup backup)
        {
            Do("tira terminal");
            Console = backup.Values.Find(v => v.Key == "console").Data;
        }

        void ITaskbarOptions.Apply(ThemeRequest request, string iconDir)
        {
            Do("barra");
        }

        void ITaskbarOptions.TurnOff()
        {
            Do("desliga barra");
        }

        void ITaskbarOptions.Uncut()
        {
            Do("barra inteira");
        }

        void ITaskbarOptions.Opaque()
        {
            Do("barra opaca");
        }

        void ITaskbarOptions.StartWithWindows() { }

        void IAnnouncer.Changed(bool colors, bool icons)
        {
            Do("avisa " + (colors ? "cores " : "") + (icons ? "icones" : ""));
        }

        void IStepLog.Mark(string step) { }

        void IStepLog.Save() { }
    }
}
