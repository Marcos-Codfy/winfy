using System;
using System.Drawing;
using System.Linq;
using Winfy.Bar.Presentation;
using Winfy.Taskbar.Application;
using Winfy.Taskbar.Domain;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>Acabamento de uma barra de tarefas: segue os botões, recorta as ilhas e mantém a borda delas.</summary>
    sealed class BarLayer : IDisposable
    {
        readonly ITaskbar bar;
        readonly IBarCut cut;
        readonly IBarTones reader;
        readonly BarTrim trim;
        readonly IslandTrack track = new IslandTrack();
        readonly BarRest rest = new BarRest();
        const int Recheck = 10; // segundos entre as releituras da cor da borda sem nenhum aviso
        Rectangle[] islands = new Rectangle[0];
        Color[] tones = new Color[0]; // cor da barra na ponta esquerda e na direita de cada ilha
        IslandShape shape;
        string shown = "",
            places = "";
        bool rimmed,
            covered;
        int movedAt,
            sampleAt,
            unread,
            measured;
        bool lightBefore;
        Slide startLeft;
        Rectangle button;

        public BarLayer(ITaskbar bar, IBarCut cut, IBarTones tones)
        {
            this.bar = bar;
            this.cut = cut;
            reader = tones;
            trim = new BarTrim(bar.Handle);
        }

        public ITaskbar Bar
        {
            get { return bar; }
        }
        public bool Moving { get; private set; }
        public bool Visible { get; private set; }

        /// <summary>As ilhas já foram recortadas na barra.</summary>
        public bool Divided
        {
            get { return cut.Done && islands.Length > 0; }
        }

        /// <summary>Deixa a ilha da bandeja, ou a do relógio nos outros monitores, fora do recorte: a de vidro ocupa o lugar.</summary>
        public bool WithoutTray;

        /// <summary>Camada viva por cima dos aplicativos; nulo quando não é usada.</summary>
        public AppsWindow Apps;

        /// <summary>Onde a bandeja original fica na tela, ou vazio se ela não está recortada.</summary>
        public Rectangle TrayArea { get; private set; }

        /// <summary>Nada mudou nesta barra há algum tempo: não há o que refazer.</summary>
        /// <param name="time">Quando os blocos foram medidos.</param>
        /// <param name="lively">O ponteiro está por perto ou algo se move nas camadas.</param>
        public bool Resting(int time, bool lively, int now)
        {
            if (bar.Stirred() || lively || Moving || time != measured)
                rest.Stir(now);
            measured = time;
            return rest.Resting(now);
        }

        /// <summary>Outra janela veio para a frente: a cor atrás da barra pode ser outra.</summary>
        public void BackgroundChanged(int now)
        {
            sampleAt = now + 450;
            rest.Stir(now);
        }

        /// <summary>Acompanha a barra. Devolve verdadeiro quando os botões saíram do lugar e vale medir de novo.</summary>
        /// <param name="parts">Blocos medidos na tela; nulo sem ilhas.</param>
        /// <param name="time">Quando os blocos foram medidos.</param>
        public bool Follow(Bitmap art, Rectangle[] parts, int time, bool light, bool centered, int now)
        {
            if (!bar.Measure())
                return false;
            var area = new Rectangle(Point.Empty, bar.Area.Size);
            if (shape == null || shape.Scale != area.Height / 48f)
                shape = new IslandShape(area.Height / 48f);

            if (light != lightBefore)
                sampleAt = now + 700; // o Windows troca a cor da barra aos poucos
            lightBefore = light;
            int delay;
            bool moved = FollowButtons(area, now, out delay);
            FollowIslands(parts, time, area, centered, moved ? delay : (int?)null, now);
            Moving = startLeft.Moving(now) || track.Moving(now);
            if (!covered && !Moving && sampleAt != 0 && now - sampleAt >= 0)
            {
                sampleAt = 0;
                Sample();
            }

            Draw(art, area, light, now);
            ShowRim();
            return moved;
        }

        bool FollowButtons(Rectangle area, int now, out int delay)
        {
            var old = button;
            button = bar.Start;
            bool moved = bar.Spots != places;
            places = bar.Spots;
            if (moved)
                movedAt = now;
            // Ao fechar um aplicativo, o Windows primeiro some com o ícone e só depois junta os outros.
            bool shrink = button.Left > old.Left;
            delay = shrink ? (covered ? 285 : 185) : 25; // a camada viva mostra os ícones um pouco depois da barra
            if (old.IsEmpty || Math.Abs(button.Left - old.Left) > area.Height * 6)
                startLeft = new Slide(button.Left);
            else
                startLeft.Go(button.Left, now, delay);
            return moved;
        }

        void FollowIslands(Rectangle[] parts, int time, Rectangle area, bool centered, int? delay, int now)
        {
            var origin = bar.Area.Location;
            var goal = IslandPlan.Goal(parts, origin, area, button, centered, time - movedAt, now - movedAt);
            var trayIsland = Rectangle.Empty;
            if (WithoutTray)
                goal = IslandPlan.TakeTray(goal, area, out trayIsland);
            if (!trayIsland.IsEmpty)
                trayIsland.Offset(origin);
            TrayArea = trayIsland;
            track.Aim(goal, now, delay);

            var next = track.At(now, area.Height);
            if (next.Length != islands.Length)
                tones = new Color[0];
            if (!next.SequenceEqual(islands))
            {
                islands = next;
                sampleAt = now + 250;
            } // relê a cor quando a barra terminar de se redesenhar
            bool cover = Apps != null && Apps.Covers && islands.Length > 0;
            if (cover != covered)
            {
                covered = cover;
                shown = "";
                if (covered)
                    Apps.BackgroundChanged();
            } // sem a borda antiga atrás, o fundo é lido de novo
            cut.Apply(islands, covered, shape);
        }

        void Draw(Bitmap art, Rectangle area, bool light, int now)
        {
            int alpha = Math.Max((byte)1, bar.Alpha);
            bool dressed = Apps != null && Apps.Visible; // a camada viva já desenha o ícone do Iniciar
            var icon = new Rectangle((int)Math.Round(startLeft.At(now)), button.Top, button.Width, button.Height);
            string look = string.Join(
                "|",
                bar.Area,
                icon,
                light,
                alpha,
                trim.Inside,
                art == null ? 0 : art.GetHashCode(),
                covered ? "" : string.Join(";", islands) + "|" + string.Join(";", tones),
                dressed
            );
            if (Apps != null)
                Apps.SetStart(art, icon);
            if (look != shown)
            {
                Paint(area.Size, dressed ? null : art, icon, alpha / 255.0, light);
                shown = look;
                if (!Moving)
                    trim.KeepBehind();
            }
            trim.KeepInFront();
        }

        void Paint(Size size, Bitmap art, Rectangle icon, double opacity, bool light)
        {
            trim.Canvas.Clear(size, shape.Spread);
            bool ready = tones.Length == islands.Length * 2;
            for (int i = 0; i < islands.Length && !covered; i++) // com o vidro por cima, só falta o ícone do Iniciar
                trim.Canvas.Island(
                    shape,
                    islands[i],
                    ready ? tones[2 * i] : Color.Black,
                    ready ? tones[2 * i + 1] : Color.Black,
                    opacity,
                    light
                );
            if (!covered)
                trim.SendAround(bar.Area.Location);
            trim.SendInside(art, icon);
        }

        // Em tela cheia a barra some, e a borda some junto.
        void ShowRim()
        {
            bool colored = covered || tones.Length > 0 && tones.Length == islands.Length * 2;
            Visible = colored && bar.Shown && (Moving && Visible || islands.Any(bar.OnTop));
            bool rim = Visible && !covered;
            if (rim == rimmed)
                return;
            rimmed = rim;
            trim.ShowRim(rim);
        }

        /// <summary>Passa à camada viva onde estão as ilhas, ou a barra toda quando ela é inteira.</summary>
        public void Dress()
        {
            var whole = new Rectangle(Point.Empty, bar.Area.Size);
            bool show = islands.Length > 0 ? Visible || !covered && bar.Shown && islands.Any(bar.OnTop) : bar.Shown && bar.OnTop(whole);
            Apps.Place(bar.Area, islands.Length > 0 ? islands : new[] { whole }, show, Moving);
        }

        /// <summary>Uma vez por segundo: repõe o que o Windows tiver desfeito e atualiza a cor da borda.</summary>
        public void Check()
        {
            trim.Check();
            cut.Check();
            if (sampleAt == 0 && !covered && (++unread >= Recheck || tones.Length != islands.Length * 2))
                Sample();
            if (rimmed)
                trim.KeepBehind();
        }

        void Sample()
        {
            unread = 0;
            tones = reader.Read(islands, tones, bar.Area.Location, shape == null ? 1 : shape.Scale, bar.OnTop);
        }

        public void Dispose()
        {
            cut.Dispose();
            trim.Dispose();
        }
    }
}
