using System.Diagnostics;

namespace TurboMoisil.Runtime;

/// <summary>For measuring how long a part of a program takes.</summary>
public static class Clock
{
    // The clock of the computer can be corrected while a program runs, so it is read only once.
    // After that, the time comes from a stopwatch, which never goes back.
    private static readonly long Start = (DateTimeOffset.UtcNow - DateTimeOffset.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;
    private static readonly Stopwatch Watch = Stopwatch.StartNew();

    /// <summary>
    /// The seconds since January 1, 1970, like System.currentTimeMillis() in Java, but not in milliseconds.
    /// It is an exact number with at most 6 decimals, so that a difference has no other digits.
    /// </summary>
    public static Rational Seconds() => new(Start + Watch.Elapsed.Ticks / TimeSpan.TicksPerMicrosecond, 1_000_000);
}
