using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>A point in the plane, with exact coordinates.</summary>
public sealed record Point(Rational X, Rational Y) : IComparable<Point>
{
    /// <summary>From left to right, then from bottom to top.</summary>
    public int CompareTo(Point? other) =>
        other is null ? 1 : (X, Y).CompareTo((other.X, other.Y));

    public override string ToString() => $"({X.ToShortText()}, {Y.ToShortText()})";
}
