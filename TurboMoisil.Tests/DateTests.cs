using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

public class DateTests
{
    [Theory]
    [InlineData("date(1867, 6, 19)", "1867-06-19")]
    [InlineData("date(33, 4, 3)", "0033-04-03")]
    [InlineData("date(-43, 3, 15)", "-0043-03-15")]
    [InlineData("dayOfWeek(date(1867, 6, 19))", "3")]
    [InlineData("dayOfWeek(date(1, 1, 1))", "1")]
    [InlineData("dayOfWeek(date(0, 12, 31))", "7")]
    [InlineData("addDays(date(0, 12, 31), 1)", "0001-01-01")]
    [InlineData("addDays(date(2000, 1, 1), -1)", "1999-12-31")]
    [InlineData("addDays(date(2000, 2, 28), 366)", "2001-02-28")]
    [InlineData("addDays(date(1600, 1, 1), 146097 * 10 ** 30)", "400000000000000000000000000001600-01-01")]
    [InlineData("addMonths(date(2024, 1, 31), 1)", "2024-02-29")]
    [InlineData("addMonths(date(2024, 1, 31), 13)", "2025-02-28")]
    [InlineData("addMonths(date(1, 1, 5), -1)", "0000-12-05")]
    [InlineData("daysBetween(date(2024, 1, 1), date(2025, 1, 1))", "366")]
    [InlineData("daysBetween(date(2025, 1, 1), date(2024, 1, 1))", "-366")]
    [InlineData("[daysInMonth(2025, m) for (m in range(1, 13))]", "[31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]")]
    [InlineData("[y for (y in [1900, 2000, 2023, 2024, 0, -4, -100]) if (isLeapYear(y))]", "[2000, 2024, 0, -4]")]
    [InlineData("concat(getYear(date(5, 6, 7)), getMonth(date(5, 6, 7)), getDay(date(5, 6, 7)))", "567")]
    public void Works_with_dates(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    // The same day in each calendar, forth and back
    [Theory]
    [InlineData("gregorian", "2026, 12, 27", "2026, 12, 27", "27 December 2026")]
    [InlineData("julian", "1859, 2, 5", "1859, 1, 24", "24 January 1859")]
    [InlineData("julian", "1, 1, 1", "1, 1, 3", "3 January 1")]
    [InlineData("julian", "1900, 3, 13", "1900, 2, 29", "29 February 1900")]
    [InlineData("hebrew", "2026, 9, 12", "5787, 7, 1", "1 Tishri 5787")]
    [InlineData("hebrew", "2027, 2, 8", "5787, 12, 1", "1 Adar I 5787")]
    [InlineData("hebrew", "2027, 3, 10", "5787, 13, 1", "1 Adar II 5787")]
    [InlineData("hebrew", "2026, 2, 18", "5786, 12, 1", "1 Adar 5786")]
    [InlineData("islamic", "2026, 12, 27", "1448, 7, 17", "17 Rajab 1448")]
    [InlineData("persian", "2025, 3, 20", "1403, 12, 30", "30 Esfand 1403")]
    [InlineData("persian", "2026, 3, 21", "1405, 1, 1", "1 Farvardin 1405")]
    [InlineData("coptic", "2026, 12, 27", "1743, 4, 18", "18 Koiak 1743")]
    [InlineData("french", "1792, 9, 22", "1, 1, 1", "1 Vendémiaire 1")]
    [InlineData("french", "1794, 7, 27", "2, 11, 9", "9 Thermidor 2")]
    [InlineData("french", "1795, 9, 22", "3, 13, 6", "6 Jours complémentaires 3")]
    [InlineData("french", "1805, 12, 31", "14, 4, 10", "10 Nivôse 14")]
    [InlineData("juche", "1912, 1, 1", "1, 1, 1", "1 January, Juche 1")]
    [InlineData("juche", "2024, 12, 31", "113, 12, 31", "31 December, Juche 113")]
    [InlineData("minguo", "2026, 2, 28", "115, 2, 28", "28 February, Minguo 115")]
    public void Knows_other_calendars(string calendar, string gregorian, string other, string expected) => Assert.Equal(
        $"{expected} true",
        Moi.Run($"print(inCalendar(date({gregorian}), \"{calendar}\"), date({other}, \"{calendar}\") == date({gregorian}));"));

    // Day after day, no calendar skips or repeats anything
    [Theory]
    [InlineData("julian", 1890, 40)]
    [InlineData("hebrew", 2000, 40)]
    [InlineData("islamic", 2000, 40)]
    [InlineData("persian", 2000, 40)]
    [InlineData("coptic", 1890, 40)]
    [InlineData("french", 1793, 12)]
    public void Every_day_has_a_date(string calendar, int from, int years)
    {
        var other = OtherCalendar.Find(calendar);
        var (previous, day) = ("", new Date(from, 1, 1));
        for (var i = 0; i < years * 365; i++, day = day.AddDays(1))
        {
            var text = other.Describe(day);
            var number = int.Parse(text[..text.IndexOf(' ')]);
            if (previous != "") Assert.True(number == 1 || number == int.Parse(previous) + 1);
            previous = $"{number}";
        }
    }

    [Fact]
    public void Agrees_with_dotnet()
    {
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
        {
            var day = DateOnly.FromDayNumber(random.Next(800_000, 3_000_000));
            var (days, months) = (random.Next(-300_000, 300_000), random.Next(-9_000, 9_000));
            var d = $"date({day.Year}, {day.Month}, {day.Day})";
            Assert.Equal(
                $"{(day.DayOfWeek == 0 ? 7 : (int)day.DayOfWeek)} {day.AddDays(days):yyyy-MM-dd} {day.AddMonths(months):yyyy-MM-dd} {days}",
                Moi.Run($"var d = {d}; print(dayOfWeek(d), addDays(d, {days}), addMonths(d, {months}), daysBetween(d, addDays(d, {days})));"));
        }
    }

    [Theory]
    [InlineData("var a = date(2024, 5, 6); var b = date(2024, 5, 6); print(a == b, a != b, a < b, a <= b, a < addDays(b, 1));", "true false false true true")]
    [InlineData("date[] v = [date(2024, 2, 1), date(-5, 1, 1), date(2024, 1, 31)]; sort(v); print(v, min(v), max(v));", "[-0005-01-01, 2024-01-31, 2024-02-01] -0005-01-01 2024-02-01")]
    [InlineData("var s = set([date(2024, 1, 2), date(2024, 1, 2), date(2024, 1, 1)]); print(s, date(2024, 1, 2) in s);", "{2024-01-01, 2024-01-02} true")]
    [InlineData("map<date, string> m = map(); m[date(1906, 1, 10)] = \"Moisil\"; print(m, m[date(1906, 1, 10)]);", "{1906-01-10: \"Moisil\"} Moisil")]
    [InlineData("var q = priorityQueue([date(2, 1, 1), date(1, 1, 1)]); print(peek(q));", "0001-01-01")]
    [InlineData("date? d = null; print(d == null); d = date(1, 1, 1); print(d);", "true\n0001-01-01")]
    [InlineData("var date = 5; print(date + 1);", "6")]
    public void Compares_dates(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("print(date(2023, 2, 29));", "There is no day 29 in month 2 of the year 2023: it has 28 days")]
    [InlineData("print(date(2023, 1, 0));", "There is no day 0 in month 1 of the year 2023: it has 31 days")]
    [InlineData("print(date(2023, 13, 1));", "There is no month 13: months go from 1 to 12")]
    [InlineData("print(inCalendar(date(1911, 12, 31), \"juche\"));", "The juche calendar goes only from 1912-01-01 to 2024-12-31")]
    [InlineData("print(inCalendar(date(2025, 1, 1), \"juche\"));", "The juche calendar goes only from 1912-01-01 to 2024-12-31")]
    [InlineData("print(date(114, 1, 1, \"juche\"));", "The juche calendar goes only from 1912-01-01 to 2024-12-31")]
    [InlineData("print(inCalendar(date(1806, 1, 1), \"french\"));", "The french calendar goes only from 1792-09-22 to 1805-12-31")]
    [InlineData("print(inCalendar(date(1911, 1, 1), \"minguo\"));", "The minguo calendar starts on 1912-01-01")]
    [InlineData("print(date(5786, 13, 1, \"hebrew\"));", "There is no month 13: months go from 1 to 12")]
    [InlineData("print(date(2, 13, 6, \"french\"));", "There is no day 6 in month 13 of the year 2: it has 5 days")]
    [InlineData("print(date(1, 1, 1, \"maya\"));", "There is no calendar named maya. The calendars are gregorian, julian, hebrew, islamic, persian, coptic, french, juche and minguo")]
    [InlineData("var c = \"maya\"; print(inCalendar(today(), c));", "There is no calendar named maya. The calendars are gregorian, julian, hebrew, islamic, persian, coptic, french, juche and minguo")]
    [InlineData("print(daysInMonth(2023, 0));", "There is no month 0: months go from 1 to 12")]
    [InlineData("print(date(2023, 1, 1) + 1);", Messages.UseAddDays)]
    [InlineData("print(date(2023, 1, 1) - date(2022, 1, 1));", Messages.UseDaysBetween)]
    [InlineData("print(padLeft(1, -1));", "The width cannot be negative")]
    [InlineData("search { print(readKey()); }", Messages.NoReadingInSearch)]
    [InlineData("calendar(1867, 13);", "There is no month 13: months go from 1 to 12")]
    [InlineData("calendar(1867);", "Usage: calendar(int year, int month): void, or calendar(): void, which starts with today")]
    [InlineData("search { calendar(); }", Messages.NoReadingInSearch)]
    [InlineData("print(readKey());", "The data ended, but the program needs a key")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("print(padLeft(7, 3), padLeft(\"abcd\", 3), concat(padRight(true, 6), \"|\"));", "", "  7 abcd true  |")]
    [InlineData("print(readKey(), readKey(), readInt(), readKey());", "ng\n 1867\n\nq", "n g 1867 q")]
    [InlineData("print(readKey(), readLine());", "g\n1867", "g 1867")]
    public void Helps_interactive_programs(string statements, string data, string expected) => Assert.Equal(expected, Moi.Run(statements, data));

    [Fact]
    public void Keys_come_from_the_keyboard_and_the_screen_is_cleared()
    {
        var keys = new Queue<string>(["n", "up"]);
        var output = new List<string>();
        var program = TypeChecker.Check(Parser.Parse(Moi.InMain("print(readKey()); clearScreen(); print(readKey(), readInt());")));
        Interpreter.Run(program, output.Add, (_, _) => { }, new InputReader(new StringReader("5"), _ => { }, keys.Dequeue), clearScreen: () => output.Add("clear"));
        Assert.Equal("n\nclear\nup 5", string.Join("\n", output));
    }

    [Theory]
    [InlineData("calendar(1867, 6);", "", "June 1867")]
    [InlineData("calendar(1867, 12);", "n", "December 1867, January 1868")]
    [InlineData("calendar(1867, 1);", "p p n q n", "January 1867, December 1866, November 1866, December 1866")]
    [InlineData("calendar(1867, 6);", "g\n-5\ng\nabc\ng", "June 1867, June -5, June -5")]
    [InlineData("calendar(1, 1);", "p", "January 1, December 0")]
    public void Moves_through_the_calendar(string statements, string data, string expected)
    {
        var lines = Moi.Run(statements, data).ReplaceLineEndings("\n").Split('\n');
        Assert.Equal(expected, string.Join(", ", lines.Where(line => line.StartsWith("      ") && line.Any(char.IsLetter)).Select(line => line.Trim())));
    }

    [Fact]
    public void Shows_today_in_the_calendar() => Assert.Contains($"[{DateTime.Today.Day}]", Moi.Run("calendar(1867, 6);", "t"));

    [Fact]
    public void Runs_the_calendar()
    {
        // The example, on another day
        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Examples", "calendar.moi")).Replace("today()", "date(1867, 5, 19)");
        var output = Moi.RunProgram(source, "n q").ReplaceLineEndings("\n");
        Assert.Contains("  13  14  15  16  17  18[19]\n", output);
        Assert.Contains(
            """
                  June 1867
            ==============================
              Mo  Tu  We  Th  Fr  Sa  Su
                                   1   2
               3   4   5   6   7   8   9
              10  11  12  13  14  15  16
              17  18  19  20  21  22  23
              24  25  26  27  28  29  30
            """.ReplaceLineEndings("\n"), output);
        Assert.EndsWith("Goodbye!", output);
    }
}
