using System;

namespace Winfy.Tray.Domain
{
    enum CalendarPage
    {
        Days,
        Months,
        Years,
    }

    /// <summary>Onde o calendário está aberto: dias de um mês, meses de um ano ou um grupo de anos.</summary>
    sealed class CalendarBook
    {
        public const int YearsPerPage = 12;
        public CalendarPage Page { get; private set; }
        public int Year { get; private set; }
        public int Month { get; private set; }

        public CalendarBook(DateTime today)
        {
            Open(today);
        }

        /// <summary>Volta para o mês da data informada.</summary>
        public void Open(DateTime day)
        {
            Year = day.Year;
            Month = day.Month;
            Page = CalendarPage.Days;
        }

        public bool Shows(DateTime day)
        {
            return Page == CalendarPage.Days && Year == day.Year && Month == day.Month;
        }

        public int FirstYear
        {
            get { return Year - Year % YearsPerPage; }
        } // pode dar 0: esse ano não existe

        public static bool Exists(int year)
        {
            return year >= 1 && year <= 9999;
        }

        /// <summary>Avança ou volta um mês, um ano ou um grupo de anos, conforme a página. Para no limite do calendário.</summary>
        public void Move(int by)
        {
            if (Page == CalendarPage.Days)
            {
                int month = Math.Max(12, Math.Min(9999 * 12 + 11, Year * 12 + Month - 1 + by));
                Year = month / 12;
                Month = month % 12 + 1;
            }
            else
                Year = Math.Max(1, Math.Min(9999, Year + by * (Page == CalendarPage.Years ? YearsPerPage : 1)));
        }

        /// <summary>Clique no título: dias, meses, anos.</summary>
        public void Up()
        {
            if (Page != CalendarPage.Years)
                Page++;
        }

        /// <summary>Volta uma página sem escolher nada. Falso se já está nos dias.</summary>
        public bool Down()
        {
            if (Page == CalendarPage.Days)
                return false;
            Page--;
            return true;
        }

        public void PickYear(int year)
        {
            if (!Exists(year))
                return;
            Year = year;
            Page = CalendarPage.Months;
        }

        public void PickMonth(int month)
        {
            if (month < 1 || month > 12)
                return;
            Month = month;
            Page = CalendarPage.Days;
        }
    }
}
