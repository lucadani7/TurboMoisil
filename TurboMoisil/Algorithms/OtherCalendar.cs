using System.Globalization;
using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Another name for the same days. A calendar only has to know when its years start and how long
/// their months are; the rest works in the same way for all of them.
/// </summary>
public abstract class OtherCalendar(string name)
{
    private static readonly string[] RomanMonths =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    ];

    private static readonly OtherCalendar[] All =
    [
        new GregorianYears("gregorian"),
        new Julian(),
        new Hebrew(),
        new Islamic(),
        new Persian(),
        new Coptic(),
        new FrenchRepublican(),
        // In both, the year 1 is 1912: in one for a birth, and in the other for a republic
        new GregorianYears("juche") { YearsBefore = 1911, Era = "Juche ", First = new Date(1912, 1, 1), Last = new Date(2024, 12, 31) },
        new GregorianYears("minguo") { YearsBefore = 1911, Era = "Minguo ", First = new Date(1912, 1, 1) }
    ];

    public static IReadOnlyList<string> Names { get; } = [.. All.Select(calendar => calendar.Name)];

    public static OtherCalendar Find(string name) =>
        All.FirstOrDefault(calendar => calendar.Name == name) ?? throw new RuntimeException(Messages.NoSuchCalendar(name, Names));

    private string Name { get; } = name;

    // The days for which the calendar can be used, or null without a limit
    protected Date? First { get; init; }
    protected Date? Last { get; init; }
    protected string Era { get; init; } = "";

    protected abstract string[] Months { get; }

    /// <summary>The number of the first day of a year. Day 1 is 1 January of the year 1, in the Gregorian calendar.</summary>
    protected abstract BigInteger NewYear(BigInteger year);

    protected abstract int DaysIn(BigInteger year, int month);

    /// <summary>The months in the order of a year.</summary>
    protected virtual IEnumerable<int> MonthsOf(BigInteger year) => Enumerable.Range(1, Months.Length);

    protected virtual string MonthName(BigInteger year, int month) => Months[month - 1];

    /// <summary>The day with a date in this calendar.</summary>
    public Date ToDate(BigInteger year, BigInteger month, BigInteger day)
    {
        RequireYear(year);
        var months = MonthsOf(year).ToList();
        if (month < 1 || month > months.Count) throw new RuntimeException(Messages.NoSuchMonth(month, months.Count));
        var last = DaysIn(year, (int)month);
        if (day < 1 || day > last) throw new RuntimeException(Messages.NoSuchDay(year, month, day, last));

        var before = months.TakeWhile(other => other != month).Sum(other => DaysIn(year, other));
        return InRange(Date.FromDayNumber(NewYear(year) + before + day - 1));
    }

    /// <summary>The date of a day, like 17 Tevet 5787.</summary>
    public string Describe(Date date)
    {
        var number = InRange(date).DayNumber;
        var year = YearOf(date);
        var rest = (int)(number - NewYear(year));
        foreach (var month in MonthsOf(year))
        {
            var length = DaysIn(year, month);
            if (rest < length) return $"{rest + 1} {MonthName(year, month)}{(Era == "" ? "" : ",")} {Era}{year}";
            rest -= length;
        }
        throw new InvalidOperationException("The months are shorter than the year");
    }

    // The first guess is almost right, because a year has about 365 days in all the calendars but one
    private BigInteger YearOf(Date date)
    {
        var year = GuessYear(date);
        while (date.DayNumber < NewYear(year)) year--;
        while (date.DayNumber >= NewYear(year + 1)) year++;
        return year;
    }

    protected abstract BigInteger GuessYear(Date date);

    protected virtual void RequireYear(BigInteger year)
    {
        if (First is null) return;
        var (first, last) = (YearOf(First), Last is null ? (BigInteger?)null : YearOf(Last));
        if (year < first || year > last) throw OutOfRange();
    }

    private Date InRange(Date date) => date.CompareTo(First) < 0 && First is not null || Last is not null && date.CompareTo(Last) > 0 ? throw OutOfRange() : date;

    private RuntimeException OutOfRange() => new(Messages.OutsideCalendar(Name, First!, Last));

    // ---------- The calendars ----------

    private sealed class GregorianYears(string name) : OtherCalendar(name)
    {
        public BigInteger YearsBefore { get; init; }
        protected override string[] Months => RomanMonths;
        protected override BigInteger NewYear(BigInteger year) => new Date(year + YearsBefore, 1, 1).DayNumber;
        protected override int DaysIn(BigInteger year, int month) => Date.DaysInMonth(year + YearsBefore, month);
        protected override BigInteger GuessYear(Date date) => date.Year - YearsBefore;
    }

    // Each fourth year is a leap one, without the exceptions of the Gregorian calendar
    private sealed class Julian() : OtherCalendar("julian")
    {
        private const int Epoch = -1;
        protected override string[] Months => RomanMonths;
        protected override BigInteger NewYear(BigInteger year) => Epoch + 365 * (year - 1) + Date.Quotient(year - 1, 4);
        protected override int DaysIn(BigInteger year, int month) =>
            month == 2 ? (year % 4).IsZero ? 29 : 28 : Date.DaysInMonth(1, month);

        // The difference grows by a day in 128 years or so
        protected override BigInteger GuessYear(Date date) => Date.Quotient((date.DayNumber - Epoch) * 4, 1461) + 1;
    }

    // Twelve months of 30 days, and a short one of 5 or 6
    private sealed class Coptic : OtherCalendar
    {
        private const int Epoch = 103_605;

        public Coptic() : base("coptic") => First = Date.FromDayNumber(Epoch);

        protected override string[] Months =>
        [
            "Thout", "Paopi", "Hathor", "Koiak", "Tobi", "Meshir", "Paremhat",
            "Parmouti", "Pashons", "Paoni", "Epip", "Mesori", "Pi Kogi Enavot"
        ];
        protected override BigInteger NewYear(BigInteger year) => Epoch + 365 * (year - 1) + Date.Quotient(year, 4);
        protected override int DaysIn(BigInteger year, int month) => month <= 12 ? 30 : year % 4 == 3 ? 6 : 5;
        protected override BigInteger GuessYear(Date date) => Date.Quotient((date.DayNumber - Epoch) * 4, 1461) + 1;
    }

    // The calculated calendar, with 11 leap years in 30. The observed one can be a day earlier or later.
    private sealed class Islamic : OtherCalendar
    {
        private const int Epoch = 227_015;

        public Islamic() : base("islamic") => First = Date.FromDayNumber(Epoch);

        protected override string[] Months =>
        [
            "Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Awwal", "Jumada al-Thani",
            "Rajab", "Shaban", "Ramadan", "Shawwal", "Dhu al-Qadah", "Dhu al-Hijjah"
        ];
        protected override BigInteger NewYear(BigInteger year) => Epoch + 354 * (year - 1) + Date.Quotient(11 * year + 3, 30);
        protected override int DaysIn(BigInteger year, int month) =>
            month % 2 == 1 || month == 12 && (11 * year + 14) % 30 < 11 ? 30 : 29;
        protected override BigInteger GuessYear(Date date) => Date.Quotient((date.DayNumber - Epoch) * 30, 10_631) + 1;
    }

    // Months follow the Moon and years the Sun, so 7 years in 19 have another month. The year starts with month 7.
    private sealed class Hebrew : OtherCalendar
    {
        private const int Epoch = -1_373_427;
        private const int Adar = 12;
        private const int Tishri = 7;

        public Hebrew() : base("hebrew") => First = Date.FromDayNumber(NewYear(1));

        protected override string[] Months =>
        [
            "Nisan", "Iyar", "Sivan", "Tammuz", "Av", "Elul", "Tishri",
            "Heshvan", "Kislev", "Tevet", "Shevat", "Adar", "Adar II"
        ];

        private static bool IsLeapYear(BigInteger year) => (7 * year + 1) % 19 < 7;

        protected override IEnumerable<int> MonthsOf(BigInteger year)
        {
            var count = IsLeapYear(year) ? 13 : 12;
            return Enumerable.Range(Tishri, count - Tishri + 1).Concat(Enumerable.Range(1, Tishri - 1));
        }

        protected override string MonthName(BigInteger year, int month) =>
            month == Adar && IsLeapYear(year) ? "Adar I" : Months[month - 1];

        // The new moon of Tishri, moved so that the holidays do not fall on some days of the week
        private static BigInteger DaysBefore(BigInteger year)
        {
            var months = Date.Quotient(235 * year - 234, 19);
            var parts = 12_084 + 13_753 * months; // 25920 in a day
            var days = 29 * months + Date.Quotient(parts, 25_920);
            return Date.Remainder(3 * (days + 1), 7) < 3 ? days + 1 : days;
        }

        protected override BigInteger NewYear(BigInteger year)
        {
            var (before, days, after) = (DaysBefore(year - 1), DaysBefore(year), DaysBefore(year + 1));
            return Epoch + days + (after - days == 356 ? 2 : days - before == 382 ? 1 : 0);
        }

        protected override int DaysIn(BigInteger year, int month)
        {
            var length = (int)(NewYear(year + 1) - NewYear(year));
            return month switch
            {
                8 => length % 10 == 5 ? 30 : 29,
                9 => length % 10 == 3 ? 29 : 30,
                Adar => IsLeapYear(year) ? 30 : 29,
                1 or 3 or 5 or Tishri or 11 => 30,
                _ => 29
            };
        }

        protected override BigInteger GuessYear(Date date) => Date.Quotient((date.DayNumber - Epoch) * 98_496, 35_975_351) + 1;
    }

    // The year starts with the spring equinox in Iran, which .NET knows how to calculate
    private sealed class Persian : OtherCalendar
    {
        private static readonly PersianCalendar Net = new();

        public Persian() : base("persian") => (First, Last) = (FromNet(Net.MinSupportedDateTime), FromNet(Net.ToDateTime(LastYear, 12, 29, 0, 0, 0, 0)));

        private const int LastYear = 9000;

        private static Date FromNet(DateTime day) => new(day.Year, day.Month, day.Day);

        protected override string[] Months =>
        [
            "Farvardin", "Ordibehesht", "Khordad", "Tir", "Mordad", "Shahrivar",
            "Mehr", "Aban", "Azar", "Dey", "Bahman", "Esfand"
        ];
        protected override BigInteger NewYear(BigInteger year) => FromNet(Net.ToDateTime((int)year, 1, 1, 0, 0, 0, 0)).DayNumber;
        protected override int DaysIn(BigInteger year, int month) => Net.GetDaysInMonth((int)year, month);
        protected override BigInteger GuessYear(Date date) => Net.GetYear(new DateTime((int)date.Year, date.Month, date.Day));
    }

    // From the Republic to Napoleon. The leap years were 3, 7 and 11.
    private sealed class FrenchRepublican : OtherCalendar
    {
        public FrenchRepublican() : base("french") => (First, Last) = (new Date(1792, 9, 22), new Date(1805, 12, 31));

        protected override string[] Months =>
        [
            "Vendémiaire", "Brumaire", "Frimaire", "Nivôse", "Pluviôse", "Ventôse", "Germinal",
            "Floréal", "Prairial", "Messidor", "Thermidor", "Fructidor", "Jours complémentaires"
        ];
        protected override BigInteger NewYear(BigInteger year) => First!.DayNumber + 365 * (year - 1) + Date.Quotient(year, 4);
        protected override int DaysIn(BigInteger year, int month) => month <= 12 ? 30 : year % 4 == 3 ? 6 : 5;
        protected override BigInteger GuessYear(Date date) => date.Year - 1791;
    }
}
