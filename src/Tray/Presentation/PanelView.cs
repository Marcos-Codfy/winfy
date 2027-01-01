using System;
using System.Collections.Generic;
using System.Drawing;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Telas que abrem a partir do painel.</summary>
    sealed class PanelLinks
    {
        public Action Wifi,
            Bluetooth,
            Sound,
            Project;
    }

    sealed class PanelView : IPopupView
    {
        static readonly Dictionary<ProjectMode, string> Modes = new Dictionary<ProjectMode, string>
        {
            { ProjectMode.Internal, "Só este PC" },
            { ProjectMode.Clone, "Duplicar" },
            { ProjectMode.Extend, "Estender" },
            { ProjectMode.External, "Só a outra" },
            { ProjectMode.Unknown, "Outra tela" },
        };
        readonly TrayService pc;
        readonly Func<Widget> over;
        readonly PanelLinks links;
        readonly Action close;

        public PanelView(TrayService service, Func<Widget> over, PanelLinks links, Action close)
        {
            pc = service;
            this.over = over;
            this.links = links;
            this.close = close;
        }

        public string Name
        {
            get { return "painel"; }
        }
        public SizeF Size
        {
            get { return new SizeF(4 * Grid.Step - Grid.Gap + 2 * Grid.Edge, 6 * Grid.Step - Grid.Gap + 2 * Grid.Edge + 1.3f); }
        }

        public Widget[] Build(float em, PointF c)
        {
            Func<TrayState> s = () => pc.State;
            var list = new List<Widget>();
            const float t = Grid.Tile,
                p = Grid.Step,
                two = 2 * Grid.Tile + Grid.Gap;
            Func<string, string, string, int, int, Action, Func<bool>, RoundTile> round = (icon, name, hint, x, y, run, on) =>
            {
                var w = Grid.At(
                    new RoundTile
                    {
                        Icon = icon,
                        Name = name,
                        Hint = hint,
                        Run = run,
                        IsOn = on,
                        State = s,
                    },
                    em,
                    c,
                    x * p,
                    y * p,
                    t,
                    t,
                    t / 2
                );
                list.Add(w);
                return w;
            };
            Action<string, string, string, int, ShellTarget> open = (icon, name, hint, x, target) =>
            {
                RoundTile w = null;
                w = round(
                    icon,
                    name,
                    hint,
                    x,
                    5,
                    () =>
                    {
                        w.Tell(icon, true, Environment.TickCount);
                        close();
                        pc.Open(target);
                    },
                    null
                );
            };
            WideTile net = null;
            net = Grid.At(
                new WideTile
                {
                    Icon = "wifi",
                    Name = "Wi-Fi",
                    Face = () => NetLinks.Icon(s().Link),
                    Title = () => NetLinks.Title(s().Link),
                    Hint = "Ver as redes. Botão direito liga e desliga",
                    IsOn = () => s().WifiOn || s().Connected,
                    State = s,
                    Leads = true,
                    Menu = pc.ToggleWifi,
                    Run = () =>
                    {
                        net.Tell(net.Icon, true, Environment.TickCount);
                        links.Wifi();
                    },
                    Detail = () => NetLinks.Detail(s()),
                },
                em,
                c,
                0,
                0,
                two,
                t,
                t / 2
            );
            list.Add(net);
            list.Add(Grid.At(new MediaTile { State = s, Name = "Tocando" }, em, c, 2 * p, 0, two, two, 1.8f));
            float my = two - 2.15f;
            Func<string, float, string, MediaKey, MiniButton> mini = (icon, x, name, key) =>
            {
                var w = Grid.At(
                    new MiniButton
                    {
                        Icon = icon,
                        Name = name,
                        Hint = name,
                        Enabled = true,
                    },
                    em,
                    c,
                    2 * p + x,
                    my,
                    1.9f,
                    1.9f,
                    .95f
                );
                w.Run = () =>
                {
                    w.Tell(w.Icon, true, Environment.TickCount);
                    pc.Media(key);
                };
                list.Add(w);
                return w;
            };
            mini("prev", .7f, "Música anterior", MediaKey.Previous).Able = () => s().CanPrevious;
            var play = mini("play", 3.4f, "Tocar ou pausar", MediaKey.PlayPause);
            play.Changing = () => s().Playing ? "pause" : "play";
            play.Size = 1.6f;
            mini("next", 6.1f, "Próxima música", MediaKey.Next).Able = () => s().CanNext;
            RoundTile blue = null;
            blue = round(
                "bluetooth",
                "Bluetooth",
                "Ver os aparelhos. Botão direito liga e desliga",
                0,
                1,
                () =>
                {
                    blue.Tell("bluetooth", true, Environment.TickCount);
                    links.Bluetooth();
                },
                () => s().BluetoothOn
            );
            blue.Menu = pc.ToggleBluetooth;
            blue.Badge = () => s().BluetoothOn && s().GadgetBattery >= 0 ? s().GadgetBattery + "%" : "";
            blue.Says = () => blue.Badge() == "" ? blue.Hint : s().Gadget + " com " + blue.Badge() + " de bateria";
            round("plane", "Modo avião", "Desligar Wi-Fi e Bluetooth", 1, 1, pc.ToggleAirplane, () => s().Airplane);
            WideTile show = null;
            show = Grid.At(
                new WideTile
                {
                    Icon = "project",
                    Name = "Projetar",
                    Hint = "Escolher o que aparece na outra tela",
                    State = s,
                    Leads = true,
                    Detail = () => s().PanelKnown ? Modes[s().Project] : "Lendo…",
                    Run = () =>
                    {
                        show.Tell("project", true, Environment.TickCount);
                        links.Project();
                    },
                },
                em,
                c,
                0,
                2 * p,
                two,
                t,
                t / 2
            );
            list.Add(show);
            round("night", "Luz noturna", "Ligar ou desligar a luz noturna", 2, 2, pc.ToggleNightLight, () => s().NightLight == true);
            round("leaf", "Economia de energia", "Ligar ou desligar a economia de energia", 3, 2, pc.ToggleEnergySaver, () =>
                s().EnergySaver == true
            );
            float full = 4 * p - Grid.Gap;
            list.Add(
                Grid.At(
                    new SliderTile
                    {
                        Icon = "sun",
                        Name = "Tela",
                        Hint = "Brilho da tela",
                        Value = () => s().Brightness,
                        Set = pc.SetBrightness,
                        State = s,
                    },
                    em,
                    c,
                    0,
                    3 * p,
                    full,
                    t,
                    1.5f
                )
            );
            list.Add(
                Grid.At(
                    new SliderTile
                    {
                        Icon = "sound",
                        Name = "Som",
                        Hint = "Alto-falante silencia. À direita, saídas e programas",
                        Value = () => s().Volume,
                        Set = pc.SetVolume,
                        Mute = pc.ToggleMute,
                        More = links.Sound,
                        State = s,
                    },
                    em,
                    c,
                    0,
                    4 * p,
                    full,
                    t,
                    1.5f
                )
            );
            open("camera", "Capturar tela", "Capturar um pedaço da tela", 0, ShellTarget.Screenshot);
            open("tasks", "Gerenciador de Tarefas", "Abrir o Gerenciador de Tarefas", 1, ShellTarget.TaskManager);
            open("timer", "Relógio", "Abrir cronômetro e alarmes", 2, ShellTarget.Stopwatch);
            open("cog", "Configurações", "Abrir as Configurações do Windows", 3, ShellTarget.Settings);
            list.Add(Grid.At(new HintLine { Words = () => over() == null ? "" : over().Help }, em, c, 0, 6 * p - .55f, full, 1.4f, 0));
            return list.ToArray();
        }
    }
}
