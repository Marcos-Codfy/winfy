using System;
using System.Drawing;
using System.Linq;
using Winfy.Tray.Domain;
using Winfy.Tray.Presentation;

namespace Winfy.Tray.Tests
{
    static class CalendarTests
    {
        static readonly DateTime Today = new DateTime(2026, 12, 23);

        static CalendarView New(Action refill = null)
        {
            return new CalendarView(() => Today, () => 1000, refill ?? (() => { }), null);
        }

        static Widget[] Items(CalendarView v)
        {
            return v.Build(15, PointF.Empty);
        }

        static void Press(CalendarView v, string name)
        {
            Items(v).Single(w => w.Name == name && w.Run != null).Run();
        }

        static string Title(CalendarView v)
        {
            return Items(v).OfType<TextTile>().First().Text;
        }

        /// <summary>Página pronta para fotografar: calendario, calendario-meses, calendario-anos ou calendario-passado.</summary>
        public static CalendarView At(string view)
        {
            var v = New();
            if (view == "calendario")
                return v;
            v.Book.Up();
            if (view != "calendario-meses")
                v.Book.Up();
            if (view == "calendario-passado")
            {
                v.Book.PickYear(2019);
                v.Book.PickMonth(5);
            }
            return v;
        }

        public static void Run(Action<string, bool, object> check)
        {
            var v = New();
            check(
                "calendário abre no mês atual",
                Title(v) == "Dezembro de 2026" && !Items(v).Any(w => w.Name == "Voltar para hoje"),
                Title(v)
            );
            Press(v, "Escolher o mês");
            check("título leva aos meses", Title(v) == "2026" && Items(v).OfType<TextTile>().Count(t => t.Marked) == 1, Title(v));
            Press(v, "Escolher o ano");
            check("ano leva à grade de anos", Title(v) == "2016 a 2027", Title(v));
            check("na grade de anos o título não é botão", !Items(v).OfType<TextTile>().First().Enabled, null);
            Press(v, "Grupo de anos anterior");
            check("volta 12 anos", Title(v) == "2004 a 2015" && !Items(v).OfType<TextTile>().Any(t => t.Marked), Title(v));
            Press(v, "2008");
            check(
                "ano escolhido mostra os meses dele, sem marcar o mês de hoje",
                Title(v) == "2008" && !Items(v).OfType<TextTile>().Any(t => t.Marked),
                Title(v)
            );
            Press(v, "fevereiro");
            check(
                "mês escolhido mostra os dias, com ano bissexto",
                Title(v) == "Fevereiro de 2008"
                    && Items(v).OfType<Label>().Any(l => l.Text == "29")
                    && !Items(v).OfType<Label>().Any(l => l.Text == "30" || l.Marked),
                Title(v)
            );
            Press(v, "Mês anterior");
            Press(v, "Mês anterior");
            check("volta mês passando pela virada do ano", Title(v) == "Dezembro de 2007", Title(v));
            Press(v, "Próximo mês");
            check("avança mês passando pela virada do ano", Title(v) == "Janeiro de 2008", Title(v));
            Press(v, "Voltar para hoje");
            check("Hoje volta e some", Title(v) == "Dezembro de 2026" && !Items(v).Any(w => w.Name == "Voltar para hoje"), Title(v));
            int fills = 0;
            v = New(() => fills++);
            Press(v, "Escolher o mês");
            Press(v, "Escolher o ano");
            check(
                "Esc volta uma página por vez e só então fecha",
                v.StepBack()
                    && v.Book.Page == CalendarPage.Months
                    && v.StepBack()
                    && v.Book.Page == CalendarPage.Days
                    && !v.StepBack()
                    && fills == 4,
                fills
            );
            var wheel = Items(v).OfType<WheelArea>().Single();
            wheel.Nudge(1, 0);
            check("roda para cima mostra o mês anterior", Title(v) == "Novembro de 2026", Title(v));
            check("a área da roda não segura o clique", !wheel.Contains(new PointF(wheel.Box.Left + 20, wheel.Box.Top + 20)), null);
            foreach (int year in new[] { 1, 9999 })
            {
                var b = new CalendarBook(new DateTime(year, year == 1 ? 1 : 12, 1));
                int by = year == 1 ? -1 : 1;
                b.Move(by);
                check("limite dos meses em " + year, b.Year == year && b.Month == (year == 1 ? 1 : 12), b.Year + "/" + b.Month);
                b.Up();
                b.Move(by);
                b.Up();
                b.Move(by);
                b.Up();
                check("limite dos anos em " + year, b.Year == year && b.Page == CalendarPage.Years, b.Year);
                v = new CalendarView(() => new DateTime(year, 6, 1), () => 0, () => { }, null);
                v.Book.Up();
                v.Book.Up();
                Items(v);
                check(
                    "não oferece ano que não existe",
                    Items(v).OfType<TextTile>().Skip(1).All(t => t.Name == "Voltar para hoje" || CalendarBook.Exists(int.Parse(t.Name))),
                    null
                );
            }
            foreach (string page in new[] { "calendario", "calendario-meses", "calendario-anos", "calendario-passado" })
            {
                v = At(page);
                var all = Items(v);
                var area = new RectangleF(0, 0, v.Size.Width * 15 + .5f, v.Size.Height * 15 + .5f);
                check(page + ": tudo dentro do painel", all.All(w => area.Contains(w.Box)), null);
                var hit = all.Where(w => !(w is WheelArea)).ToArray();
                check(
                    page + ": nada por cima de nada",
                    !hit.Any(a =>
                        hit.Any(b =>
                            a != b && RectangleF.Intersect(a.Box, b.Box).Width > .5f && RectangleF.Intersect(a.Box, b.Box).Height > .5f
                        )
                    ),
                    null
                );
            }
        }
    }
}
