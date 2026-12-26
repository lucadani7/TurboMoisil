using TurboMoisil.Algorithms;

namespace TurboMoisil.Runtime;

/// <summary>The calendar that calendar() opens. The keys move through the months, until q.</summary>
public sealed class MonthCalendar(Date today, InputReader input, Action<string> print, Action clearScreen)
{
    private const int CellWidth = 4;
    private const int DaysInWeek = 7;
    private const int MonthsInYear = 12;
    private static readonly string[] Months =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    ];

    /// <summary>Starts with the month of a date. Without a keyboard, it ends after the last key from the data.</summary>
    public void Open(Date shown)
    {
        while (true)
        {
            clearScreen();
            print(PageOf(shown));
            if (!input.HasKey()) return;
            switch (input.ReadKey())
            {
                case "n" or "right": shown = shown.AddMonths(1); break;
                case "p" or "left": shown = shown.AddMonths(-1); break;
                case "down": shown = shown.AddMonths(MonthsInYear); break;
                case "up": shown = shown.AddMonths(-MonthsInYear); break;
                case "t": shown = today; break;
                case "g":
                    input.Ask("\nEnter year: ");
                    if (!input.HasKey()) return;
                    // Anything else than a year changes nothing
                    if (TextFunctions.ParseInt(input.ReadLine().Trim()) is { } year) shown = new Date(year, shown.Month, 1);
                    break;
                case "q" or "escape":
                    print("\nGoodbye!");
                    return;
            }
        }
    }

    private string PageOf(Date shown)
    {
        var cells = Enumerable.Repeat("", new Date(shown.Year, shown.Month, 1).DayOfWeek - 1)
            .Concat(Enumerable.Range(1, Date.DaysInMonth(shown.Year, shown.Month)).Select(day =>
                (shown.Year, shown.Month, day) == (today.Year, today.Month, today.Day) ? $"[{day}]" : $"{day}"));
        var weeks = cells.Chunk(DaysInWeek).Select(week => string.Concat(week.Select(cell => cell.PadLeft(CellWidth))));
        return string.Join("\n",
        [
            new string('=', 30),
            $"      {Months[shown.Month - 1]} {shown.Year}",
            new string('=', 30),
            "  Mo  Tu  We  Th  Fr  Sa  Su",
            .. weeks,
            "",
            new string('-', 30),
            " [n] Next | [p] Prev | [g] Year",
            " [t] Today| [q] Exit",
            new string('-', 30)
        ]);
    }
}
