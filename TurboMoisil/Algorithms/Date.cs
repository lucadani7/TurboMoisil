using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// A day of the Gregorian calendar, whose rules are used for every year, also before 1582.
/// The year before 1 is 0, and the one before it is -1.
/// </summary>
public sealed record Date : IComparable<Date>
{
    private const int MonthsInYear = 12;
    private const int DaysInWeek = 7;
    private const int DaysInCommonYear = 365;
    private const int February = 2;

    // After 400 years, the calendar repeats, also with the same days of the week
    private const int YearsInCycle = 400;
    private const int DaysInCycle = 146_097;

    public BigInteger Year { get; }
    public int Month { get; }
    public int Day { get; }

    public Date(BigInteger year, BigInteger month, BigInteger day)
    {
        var last = DaysInMonth(year, month);
        if (day < 1 || day > last) throw new RuntimeException(Messages.NoSuchDay(year, month, day, last));
        (Year, Month, Day) = (year, (int)month, (int)day);
    }

    /// <summary>The day on the clock of this computer.</summary>
    public static Date Today()
    {
        var now = DateTime.Today;
        return new Date(now.Year, now.Month, now.Day);
    }

    public static bool IsLeapYear(BigInteger year) => (year % 4).IsZero && (!(year % 100).IsZero || (year % YearsInCycle).IsZero);

    public static int DaysInMonth(BigInteger year, BigInteger month)
    {
        if (month < 1 || month > MonthsInYear) throw new RuntimeException(Messages.NoSuchMonth(month, MonthsInYear));
        if (month == February) return IsLeapYear(year) ? 29 : 28;
        return month == 4 || month == 6 || month == 9 || month == 11 ? 30 : 31;
    }

    /// <summary>From 1, which is Monday, to 7, which is Sunday.</summary>
    public int DayOfWeek => (int)(Remainder(DayNumber - 1, DaysInWeek) + 1);

    public Date AddDays(BigInteger days) => FromDayNumber(DayNumber + days);

    /// <summary>A day that the new month does not have becomes its last one: a month after 31 January is 28 or 29 February.</summary>
    public Date AddMonths(BigInteger months)
    {
        var total = Year * MonthsInYear + (Month - 1) + months;
        var month = (int)Remainder(total, MonthsInYear) + 1;
        var year = (total - (month - 1)) / MonthsInYear;
        return new Date(year, month, Math.Min(Day, DaysInMonth(year, month)));
    }

    /// <summary>How many days to add to the first date to get the second.</summary>
    public static BigInteger DaysBetween(Date from, Date to) => to.DayNumber - from.DayNumber;

    // 1 January of the year 1, which was a Monday, is day 1
    public BigInteger DayNumber
    {
        get
        {
            var before = Year - 1;
            var leapYears = Quotient(before, 4) - Quotient(before, 100) + Quotient(before, YearsInCycle);
            BigInteger number = before * DaysInCommonYear + leapYears + Day;
            for (var month = 1; month < Month; month++) number += DaysInMonth(Year, month);
            return number;
        }
    }

    public static Date FromDayNumber(BigInteger number)
    {
        // First the cycle of 400 years, then the year in it, and then the month
        var cycle = Quotient(number - 1, DaysInCycle);
        var rest = (int)(number - 1 - cycle * DaysInCycle);
        var yearInCycle = 0;
        while (rest >= DaysInYear(yearInCycle + 1)) rest -= DaysInYear(++yearInCycle);
        var year = cycle * YearsInCycle + yearInCycle + 1;

        var month = 1;
        while (rest >= DaysInMonth(year, month)) rest -= DaysInMonth(year, month++);
        return new Date(year, month, rest + 1);
    }

    private static int DaysInYear(int year) => IsLeapYear(year) ? DaysInCommonYear + 1 : DaysInCommonYear;

    // Unlike / and %, these also work for years before 1
    internal static BigInteger Quotient(BigInteger a, int b) => (a - Remainder(a, b)) / b;
    internal static BigInteger Remainder(BigInteger a, int b) => (a % b + b) % b;

    public int CompareTo(Date? other) => other is null ? 1 : (Year, Month, Day).CompareTo((other.Year, other.Month, other.Day));

    /// <summary>1867-06-19, so that the order of the texts is the order of the days.</summary>
    public override string ToString() => $"{(Year.Sign < 0 ? "-" : "")}{BigInteger.Abs(Year):D4}-{Month:D2}-{Day:D2}";
}
