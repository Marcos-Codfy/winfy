using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Programa escondido atrás da setinha. Botão esquerdo abre; direito mostra o menu dele.</summary>
    sealed class AppTile : Widget, IDisposable
    {
        readonly Bitmap picture;
        readonly bool plain;
        readonly int tone;

        public AppTile(HiddenIcon icon, int tone)
        {
            this.tone = tone;
            plain = icon.Plain;
            Icon = "app";
            Name = Hint = icon.Name;
            int n = Math.Max(1, icon.Size);
            picture = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            if (icon.Pixels.Length != n * n)
                return;
            var data = picture.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(icon.Pixels, 0, data.Scan0, icon.Pixels.Length);
            picture.UnlockBits(data);
        }

        protected override void Draw(Painter p, int now)
        {
            DrawTile(p, now, 0, tone);
            double h = hover.At(now),
                grow = Story(now).ScaleX * (1 + .12 * h);
            float s = (float)(1.6 * p.Em * grow);
            var box = Middle(Box, s, s);
            box.Offset(0, (float)(-.08 * p.Em * h));
            p.Picture(picture, box, plain ? p.Look.Tones[tone] : (int?)null);
        }

        public void Dispose()
        {
            picture.Dispose();
        }
    }

    /// <summary>Os programas que o Windows guarda atrás da setinha, no vidro da bandeja.</summary>
    sealed class HiddenView : IPopupView
    {
        readonly HiddenService hidden;
        readonly Func<Widget> over;
        readonly Action<HiddenIcon, bool> press;
        readonly Action choose;

        public HiddenView(HiddenService hidden, Func<Widget> over, Action<HiddenIcon, bool> press, Action choose)
        {
            this.hidden = hidden;
            this.over = over;
            this.press = press;
            this.choose = choose;
        }

        int Count
        {
            get { return hidden.Icons == null ? 0 : hidden.Icons.Length; }
        }
        int Columns
        {
            get { return Count > 9 ? 4 : 3; }
        }
        public string Name
        {
            get { return "ocultos"; }
        }
        public SizeF Size
        {
            get { return new SizeF(Columns * Grid.Step - Grid.Gap + 2 * Grid.Edge, Rows + 3.2f + 2 * Grid.Edge); }
        }
        float Rows
        {
            get { return Math.Max(1, (Count + Columns - 1) / Columns) * Grid.Step + 1.4f; }
        }

        public Widget[] Build(float em, PointF c)
        {
            var icons = hidden.Icons ?? new HiddenIcon[0];
            int columns = Columns;
            float full = columns * Grid.Step - Grid.Gap;
            var list = new List<Widget>();
            for (int i = 0; i < icons.Length; i++)
            {
                var icon = icons[i];
                // A última linha incompleta fica centralizada.
                int row = i / columns,
                    inRow = Math.Min(columns, icons.Length - row * columns);
                float shift = (columns - inRow) * Grid.Step / 2;
                var w = Grid.At(
                    new AppTile(icon, i % 4),
                    em,
                    c,
                    shift + i % columns * Grid.Step,
                    row * Grid.Step,
                    Grid.Tile,
                    Grid.Tile,
                    Grid.Tile / 2
                );
                w.Run = () =>
                {
                    w.Tell("app", true, Environment.TickCount);
                    press(icon, false);
                };
                w.Menu = () =>
                {
                    w.Tell("app", true, Environment.TickCount);
                    press(icon, true);
                };
                list.Add(w);
            }
            if (icons.Length == 0)
                list.Add(
                    Grid.At(
                        new Label
                        {
                            Text =
                                hidden.Failed ? "Não consegui ler. Tente de novo."
                                : hidden.Icons == null ? "Lendo…"
                                : "Nenhum ícone oculto",
                            Size = hidden.Failed ? .86f : 1,
                        },
                        em,
                        c,
                        0,
                        0,
                        full,
                        Grid.Tile,
                        0
                    )
                );
            list.Add(Grid.At(new HintLine { Words = () => over() == null ? "" : over().Hint }, em, c, 0, Rows - 1.75f, full, 1.4f, 0));
            RowTile cog = null;
            cog = Grid.At(
                new RowTile
                {
                    Icon = "cog",
                    Name = "Escolher ícones",
                    Hint = "O que fica na barra e o que fica aqui",
                    Run = () =>
                    {
                        cog.Tell("cog", true, Environment.TickCount);
                        choose();
                    },
                },
                em,
                c,
                0,
                Rows,
                full,
                3.2f,
                1.6f
            );
            list.Add(cog);
            return list.ToArray();
        }
    }
}
