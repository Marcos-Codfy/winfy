using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Winfy.Bar;
using Winfy.Common;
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

        readonly WatchedFolder folder;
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
        byte alpha = 255;
        DateTime alphaAt;

        public TaskbarHost(string dataDir, Action<Exception> log)
        {
            folder = new WatchedFolder(dataDir);
            files = new BarFiles(dataDir);
            tray = new TrayHost(dataDir, folder, log);
            glass = new BarGlassHost(dataDir, folder, log);
            notices = new NoticeHost(dataDir, folder, log);
            wheels = new WheelHost(dataDir, folder, log);
            art = new StartArt(files.StartIcon, folder);
            opening = new TaskbarOpening(bars, new Curtain(() => TaskbarGlass.AlphaIn(files.Alpha)), new StartClock(dataDir));
            front.Changed += FrontChanged;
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
            folder.Dispose();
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
                bool whole = refreshAt == 0 || now - refreshAt >= 0;
                if (whole)
                {
                    refreshAt = now + (opening.Building ? 150 : ToNextSecond());
                    ReadAlpha();
                    if (!files.NeededWith(folder.Has, alpha))
                    {
                        timer.Stop();
                        ExitThread();
                        return;
                    }
                    Refresh();
                }
                bool moving = false;
                foreach (var pair in layers)
                    moving |= Follow(pair.Key, pair.Value, whole, now);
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

        // A volta de cada segundo acompanha o relógio do Windows: o minuto troca na hora certa.
        static int ToNextSecond()
        {
            int left = 1000 - DateTime.Now.Millisecond + 15;
            return left < 300 ? left + 1000 : left;
        }

        void FrontChanged()
        {
            int now = Environment.TickCount;
            glass.BackgroundChanged();
            foreach (var l in layers.Values)
                l.BackgroundChanged(now);
            if (measureAt == 0)
                measureAt = now + IslandPlan.Settled; // um programa pode ter aberto ou fechado
        }

        /// <param name="whole">Uma vez por segundo passa por tudo, mesmo em repouso.</param>
        bool Follow(IntPtr bar, BarLayer layer, bool whole, int now)
        {
            int time = 0;
            layer.Apps = glass.Of(bar);
            var blocks = parts.On ? parts.Of(bar, out time) : null;
            bool resting = layer.Resting(time, opening.Building || layer.Apps != null && layer.Apps.Busy, now);
            if (resting && !whole)
                return false;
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

        void ReadAlpha()
        {
            var time = folder.Written(files.Alpha);
            if (time == alphaAt)
                return;
            alpha = TaskbarGlass.AlphaIn(files.Alpha);
            alphaAt = time;
        }

        // Cerca de uma vez por segundo: relê as opções, procura barras novas e refaz a transparência delas.
        void Refresh()
        {
            parts.On = folder.Has(files.Islands);
            glass.Refresh(parts.On, alpha);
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
            TaskbarGlass.Keep(alpha);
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
