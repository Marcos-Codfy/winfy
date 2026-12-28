using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using Winfy.Bar;
using Winfy.Notice;
using Winfy.Taskbar.Domain;
using Winfy.Taskbar.Infrastructure;
using Winfy.Tray;
using Winfy.Tray.Presentation;
using Winfy.Wheel;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>
    /// Processo que fica aberto cuidando da barra: ícone do tema no botão Iniciar, ilhas, bandeja, avisos e roletas.
    /// Usa janelas do próprio Winfy presas à barra, que deixam os cliques passarem. Ao sair, devolve a barra original.
    /// </summary>
    sealed class TaskbarHost : ApplicationContext
    {
        const int Quick = 25,
            Calm = 80; // intervalo do relógio enquanto a barra é montada e depois
        const string Explorer = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\";

        readonly BarFiles files;
        readonly TrayHost tray;
        readonly BarGlassHost glass;
        readonly NoticeHost notices;
        readonly WheelHost wheels;
        readonly TaskbarParts parts = new TaskbarParts();
        readonly TaskbarOpening opening;
        readonly StartArt art;
        readonly Dictionary<IntPtr, BarLayer> layers = new Dictionary<IntPtr, BarLayer>();
        readonly Dictionary<IntPtr, IntPtr> hooks = new Dictionary<IntPtr, IntPtr>();
        readonly Timer timer = new Timer { Interval = Quick };
        readonly FramePacer pacer;
        readonly WinEvent onWindows,
            onMove; // guardados para o coletor de lixo não apagar enquanto o Windows usa
        readonly IntPtr[] windowHooks;
        bool light,
            centered = true,
            inside;
        int refreshAt,
            measureAt;

        public TaskbarHost(string dataDir, Action<Exception> log)
        {
            files = new BarFiles(dataDir);
            tray = new TrayHost(dataDir, log);
            glass = new BarGlassHost(dataDir, log);
            notices = new NoticeHost(dataDir, log);
            wheels = new WheelHost(dataDir, log);
            art = new StartArt(files.StartIcon);
            opening = new TaskbarOpening(dataDir, () => TaskbarGlass.AlphaIn(files.Alpha));
            onWindows = delegate
            {
                glass.BackgroundChanged();
            }; // janela trocou ou parou de ser arrastada: o fundo pode ter mudado
            windowHooks = new[]
            {
                SetWinEventHook(3, 3, IntPtr.Zero, onWindows, 0, 0, 2),
                SetWinEventHook(0xB, 0xB, IntPtr.Zero, onWindows, 0, 0, 2),
            };
            onMove = (hook, kind, window, item, child, thread, time) =>
            {
                if (item == 0 && layers.Values.Any(l => l.Owns(window)))
                    Update();
            };
            pacer = new FramePacer(Update);
            timer.Tick += delegate
            {
                Update();
            };
            timer.Start();
        }

        /// <summary>Devolve a barra inteira, até em caso de erro.</summary>
        public void Clear()
        {
            foreach (var h in hooks.Values.Concat(windowHooks))
                UnhookWinEvent(h);
            hooks.Clear();
            opening.Dispose();
            pacer.Dispose();
            glass.Dispose();
            notices.Dispose();
            wheels.Dispose();
            foreach (var l in layers.Values)
                l.Dispose();
            layers.Clear();
            tray.Dispose();
        }

        // Roda a cada quadro enquanto algo se move e poucas vezes por segundo no resto do tempo.
        void Update()
        {
            if (inside)
                return; // aviso do Windows no meio de um quadro
            inside = true;
            try
            {
                int now = Environment.TickCount;
                if (opening.Building && !opening.Arrived(now))
                    return;
                if (refreshAt == 0 || now - refreshAt >= 0)
                {
                    refreshAt = now + (opening.Building ? 150 : 1000);
                    if (!files.Needed)
                    {
                        timer.Stop();
                        ExitThread();
                        return;
                    }
                    Refresh();
                }
                bool moving = false;
                foreach (var pair in layers)
                    moving |= Follow(pair.Key, pair.Value, now);
                if (measureAt != 0 && now - measureAt >= 0)
                {
                    measureAt = 0;
                    parts.Hurry();
                }
                if (opening.Building)
                    CheckOpening(now);
                if (moving)
                    pacer.Ask(); // no ritmo da tela
            }
            finally
            {
                inside = false;
            }
        }

        bool Follow(IntPtr bar, BarLayer layer, int now)
        {
            int time = 0;
            layer.Apps = glass.Of(bar);
            var blocks = parts.On ? parts.Of(bar, out time) : null;
            if (layer.Follow(art.Image, blocks, time, light, centered, now))
                measureAt = now + IslandPlan.Settled;
            if (layer.Apps != null)
                glass.Try(layer.Dress);
            if (layer.Main)
                tray.Place(layer.TrayArea, layer.Visible, now);
            return layer.Moving || layer.Apps != null && layer.Apps.Lively;
        }

        void CheckOpening(int now)
        {
            var main = layers.Values.FirstOrDefault(l => l.Main);
            bool islands = !parts.On || main != null && main.Divided;
            bool apps = main != null && (!glass.On || main.Apps != null && main.Apps.Visible);
            opening.Check(islands, apps, !tray.On || tray.Ready, now);
            if (!opening.Building)
                timer.Interval = Calm;
        }

        // Cerca de uma vez por segundo: relê as opções, procura barras novas e refaz a transparência delas.
        void Refresh()
        {
            parts.On = File.Exists(files.Islands);
            glass.Refresh(parts.On, TaskbarGlass.AlphaIn(files.Alpha));
            notices.Refresh();
            if (!opening.Building)
                wheels.Refresh();
            art.Refresh();
            centered = Option(@"Explorer\Advanced", "TaskbarAl", 1);
            light = Option(@"Themes\Personalize", "SystemUsesLightTheme", 0);
            FindBars();
            tray.Refresh(parts.On);
            foreach (var l in layers.Values)
            {
                l.Check();
                l.WithoutTray = l.Main && tray.On;
            }
            if (opening.Hidden)
                return;
            TaskbarGlass.SetFrom(files.Alpha);
            opening.Second();
        }

        static bool Option(string key, string name, int normal)
        {
            return Convert.ToInt32(Registry.GetValue(Explorer + key, name, normal) ?? normal) == 1;
        }

        void FindBars()
        {
            foreach (var bar in TaskbarGlass.Bars().Where(b => !layers.ContainsKey(b)))
            {
                layers[bar] = new BarLayer(bar);
                uint process,
                    thread = GetWindowThreadProcessId(bar, out process);
                hooks[bar] = SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, onMove, process, thread, 0); // o Windows avisa quando um botão muda de lugar
            }
            foreach (var bar in layers.Keys.Where(b => !IsWindow(b)).ToArray())
            {
                UnhookWinEvent(hooks[bar]);
                hooks.Remove(bar);
                glass.Drop(bar);
                layers[bar].Dispose();
                layers.Remove(bar);
            }
        }

        delegate void WinEvent(IntPtr hook, uint kind, IntPtr window, int item, int child, uint thread, uint time);

        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(
            uint first,
            uint last,
            IntPtr module,
            WinEvent callback,
            uint process,
            uint thread,
            uint flags
        );

        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);
    }
}
