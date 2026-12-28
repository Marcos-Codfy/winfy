using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Texto que se clica: o título, um mês, um ano ou "Hoje".</summary>
    sealed class TextTile : Widget
    {
        public string Text = "";
        public float Size = 1;
        public bool Marked,
            Lifted;

        protected override void Draw(Painter p, int now)
        {
            p.Fill(Box, Radius, 0xFFFFFF, (Lifted ? p.Look.Lift : 0) + .14 * hover.At(now));
            if (Marked)
                p.Fill(Box, Radius, p.Look.On[1], 1);
            if (!Marked)
            {
                p.Text(Text, Box, Size, true, Side.Center, 1);
                return;
            }
            using (var b = new SolidBrush(p.Of(p.Look.OnInk, 1)))
            using (
                var f = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                }
            )
            using (var font = new Font("Segoe UI Semibold", Size * p.Em, FontStyle.Regular, GraphicsUnit.Pixel))
                p.G.DrawString(Text, font, b, Box, f);
        }
    }

    /// <summary>Recebe a roda do mouse em toda a área, sem aparecer nem segurar o clique.</summary>
    sealed class WheelArea : Widget
    {
        public Action<int> Turn;

        public override bool Contains(PointF p)
        {
            return false;
        }

        public override bool Nudge(int steps, int now)
        {
            Turn(steps);
            return true;
        }

        protected override void Draw(Painter p, int now) { }
    }

    /// <summary>Calendário com três páginas: dias, meses e anos.</summary>
    sealed class CalendarView : IPopupView, IStepBack
    {
        static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");
        const float Cell = 2.4f,
            Wide = 7 * Cell,
            Top = 2.6f,
            Foot = 2.8f + 7 * Cell + .9f;
        readonly Func<DateTime> today;
        readonly Func<int> clock;
        readonly Action refill;
        readonly CalendarBook book;
        readonly MiniButton before,
            after;
        readonly TextTile title,
            back;
        readonly RowTile bell;
        readonly WheelArea wheel;
        bool entering;

        public CalendarView(Func<DateTime> today, Func<int> clock, Action refill, Action notifications)
        {
            this.today = today;
            this.clock = clock;
            this.refill = refill;
            book = new CalendarBook(today());
            before = new MiniButton { Icon = "back", Run = () => Go(() => book.Move(-1), false) };
            after = new MiniButton { Icon = "forward", Run = () => Go(() => book.Move(1), false) };
            title = new TextTile { Size = 1.1f, Run = () => Go(book.Up, true) };
            back = new TextTile
            {
                Text = "Hoje",
                Name = "Voltar para hoje",
                Lifted = true,
                Run = () => Go(() => book.Open(today()), true),
            };
            bell = new RowTile { Icon = "bell", Name = "Notificações" };
            bell.Run = () =>
            {
                bell.Tell("bell", true, Environment.TickCount);
                notifications();
            };
            wheel = new WheelArea { Turn = steps => Go(() => book.Move(-steps), false) }; // para cima: passado
        }

        public string Name
        {
            get { return "calendario"; }
        }
        public SizeF Size
        {
            get { return new SizeF(Wide + 2 * Grid.Edge, 2.8f + 7 * Cell + 4.2f + 2 * Grid.Edge); }
        }
        public CalendarBook Book
        {
            get { return book; }
        }

        /// <summary>Esc: dos anos para os meses, dos meses para os dias. Nos dias, quem trata é a janela.</summary>
        public bool StepBack()
        {
            if (!book.Down())
                return false;
            entering = true;
            refill();
            return true;
        }

        void Go(Action change, bool newPage)
        {
            change();
            entering = newPage;
            refill();
        }

        public Widget[] Build(float em, PointF c)
        {
            var now = today();
            var list = new List<Widget>();
            string unit =
                book.Page == CalendarPage.Days ? "mês"
                : book.Page == CalendarPage.Months ? "ano"
                : "grupo de anos";
            before.Name = char.ToUpper(unit[0], Pt) + unit.Substring(1) + " anterior";
            after.Name = "Próximo " + unit;
            title.Text = Title();
            title.Name = book.Page == CalendarPage.Days ? "Escolher o mês" : "Escolher o ano";
            title.Enabled = book.Page != CalendarPage.Years;
            list.Add(Grid.At(wheel, em, c, 0, 0, Wide, Foot, 0));
            list.Add(Grid.At(before, em, c, 0, 0, 2.1f, 2.1f, 1.05f));
            list.Add(Grid.At(title, em, c, 2.4f, 0, Wide - 4.8f, 2.1f, 1.05f));
            list.Add(Grid.At(after, em, c, Wide - 2.1f, 0, 2.1f, 2.1f, 1.05f));
            int start = list.Count;
            if (book.Page == CalendarPage.Days)
                Days(list, em, c, now);
            else
                Choices(list, em, c, now);
            if (entering)
                for (int i = start; i < list.Count; i++)
                    list[i].Born = clock() + (int)((list[i].Box.Top - list[start].Box.Top) / em * 9); // linha por linha
            entering = false;
            bool here = book.Shows(now);
            list.Add(Grid.At(bell, em, c, 0, Foot, here ? Wide : Wide - 5.2f, 3.2f, 1.6f));
            if (!here)
                list.Add(Grid.At(back, em, c, Wide - 4.6f, Foot, 4.6f, 3.2f, 1.6f));
            return list.ToArray();
        }

        string Title()
        {
            if (book.Page == CalendarPage.Months)
                return book.Year.ToString();
            if (book.Page == CalendarPage.Years)
                return Math.Max(1, book.FirstYear) + " a " + Math.Min(9999, book.FirstYear + CalendarBook.YearsPerPage - 1);
            string month = Pt.DateTimeFormat.GetMonthName(book.Month);
            return char.ToUpper(month[0], Pt) + month.Substring(1) + " de " + book.Year;
        }

        void Days(List<Widget> list, float em, PointF c, DateTime now)
        {
            for (int i = 0; i < 7; i++)
                list.Add(Grid.At(new Label { Text = "DSTQQSS".Substring(i, 1), Size = .86f }, em, c, i * Cell, Top, Cell, Cell, 0));
            int skip = (int)new DateTime(book.Year, book.Month, 1).DayOfWeek;
            bool here = book.Shows(now);
            for (int d = 1; d <= DateTime.DaysInMonth(book.Year, book.Month); d++)
            {
                int at = skip + d - 1;
                list.Add(
                    Grid.At(
                        new Label
                        {
                            Text = d.ToString(),
                            Marked = here && d == now.Day,
                            Strong = true,
                            Size = .94f,
                        },
                        em,
                        c,
                        at % 7 * Cell,
                        Top + (at / 7 + 1) * Cell,
                        Cell,
                        Cell,
                        0
                    )
                );
            }
        }

        // Meses e anos usam a mesma grade de 3 por 4.
        void Choices(List<Widget> list, float em, PointF c, DateTime now)
        {
            const float w = Wide / 3,
                h = 7 * Cell / 4,
                gap = .35f;
            bool months = book.Page == CalendarPage.Months;
            for (int i = 0; i < 12; i++)
            {
                int value = months ? i + 1 : book.FirstYear + i;
                if (!months && !CalendarBook.Exists(value))
                    continue;
                string name = months ? Pt.DateTimeFormat.GetMonthName(value) : value.ToString();
                list.Add(
                    Grid.At(
                        new TextTile
                        {
                            Name = name,
                            Text = months ? char.ToUpper(name[0], Pt) + name.Substring(1, 2) : name,
                            Marked = months ? book.Year == now.Year && value == now.Month : value == now.Year,
                            Run = () =>
                                Go(
                                    () =>
                                    {
                                        if (months)
                                            book.PickMonth(value);
                                        else
                                            book.PickYear(value);
                                    },
                                    true
                                ),
                        },
                        em,
                        c,
                        i % 3 * w + gap / 2,
                        Top + i / 3 * h + gap / 2,
                        w - gap,
                        h - gap,
                        1.2f
                    )
                );
            }
        }
    }
}
