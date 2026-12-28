using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Winfy.Bar;
using Winfy.Desktop.Infrastructure;
using Winfy.Notice;
using Winfy.Startup.Infrastructure;
using Winfy.Taskbar.Application;
using Winfy.Taskbar.Domain;
using Winfy.Taskbar.Infrastructure;
using Winfy.Taskbar.Presentation;
using Winfy.Tray;
using Winfy.Tray.Presentation;
using Winfy.Wheel;

namespace Winfy.Taskbar
{
    /// <summary>
    /// Processo que fica aberto cuidando da barra: ícone do tema no botão Iniciar, ilhas, bandeja, avisos e roletas.
    /// Usa janelas do próprio Winfy presas à barra, que deixam os cliques passarem. Ao sair, devolve a barra original.
    /// </summary>
    sealed class TaskbarHost : ApplicationContext
    {
        const int Quick = 25,
            Calm = 80; // intervalo do relógio enquanto a barra é montada e depois

        readonly BarFiles files;
        readonly TrayHost tray;
        readonly BarGlassHost glass;
        readonly NoticeHost notices;
        readonly WheelHost wheels;
        readonly TaskbarParts parts = new TaskbarParts();
        readonly TaskbarOpening opening;
        readonly StartArt art;
        readonly Dictionary<IntPtr, BarLayer> layers = new Dictionary<IntPtr, BarLayer>();
        readonly Dictionary<IntPtr, WinEvents> moves = new Dictionary<IntPtr, WinEvents>(); // o Windows avisa quando um botão muda de lugar
        readonly WindowsTaskbars bars = new WindowsTaskbars();
        readonly BarTones tones = new BarTones();
        readonly FrontWatch front = new FrontWatch();
        readonly Timer timer = new Timer { Interval = Quick };
        readonly FramePacer pacer;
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
            opening = new TaskbarOpening(bars, new Curtain(() => TaskbarGlass.AlphaIn(files.Alpha)), new StartClock(dataDir));
            front.Changed += glass.BackgroundChanged;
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
            front.Dispose();
            foreach (var m in moves.Values)
                m.Dispose();
            moves.Clear();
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
            tray.Place(bar, layer.Bar.Main, layer.TrayArea, layer.Bar.Monitor, layer.Visible, now);
            return layer.Moving || layer.Apps != null && layer.Apps.Lively;
        }

        void CheckOpening(int now)
        {
            var main = layers.Values.FirstOrDefault(l => l.Bar.Main);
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
            centered = TaskbarSettings.Centered;
            light = TaskbarSettings.Light;
            FindBars();
            tray.Refresh(parts.On);
            foreach (var l in layers.Values)
            {
                l.Check();
                l.WithoutTray = tray.On;
            }
            if (opening.Hidden)
                return;
            TaskbarGlass.SetFrom(files.Alpha);
            opening.Second();
        }

        void FindBars()
        {
            foreach (var bar in bars.All.Where(b => !layers.ContainsKey(b)))
            {
                layers[bar] = new BarLayer(new WindowsTaskbar(bar), new BarCut(bar), tones);
                moves[bar] = new WinEvents(OnMove).WatchThreadOf(bar, WinEvents.Moved);
            }
            foreach (var bar in layers.Keys.Where(b => !layers[b].Bar.Alive).ToArray())
            {
                moves[bar].Dispose();
                moves.Remove(bar);
                glass.Drop(bar);
                tray.Drop(bar);
                layers[bar].Dispose();
                layers.Remove(bar);
            }
        }

        void OnMove(IntPtr window)
        {
            if (layers.Values.Any(l => l.Bar.Owns(window)))
                Update();
        }
    }
}
