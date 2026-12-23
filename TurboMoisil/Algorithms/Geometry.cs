using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Computational geometry without rounding errors, because coordinates are fractions.</summary>
public static class Geometry
{
    private static readonly Rational Zero = new(0, 1);

    // ---------- Points and lines ----------

    /// <summary>
    /// Twice the area of the triangle a, b, c: positive when going from a to b to c turns left,
    /// negative when it turns right, and 0 when the points are on one line.
    /// </summary>
    private static Rational Cross(Point a, Point b, Point c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    /// <summary>1 for a left turn, -1 for a right turn, 0 for points on one line.</summary>
    public static int Orientation(Point a, Point b, Point c) => Cross(a, b, c).Numerator.Sign;

    public static Rational SquaredDistance(Point a, Point b)
    {
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        return dx * dx + dy * dy;
    }

    private static void RequireLine(Point a, Point b)
    {
        if (a == b) throw new RuntimeException(Messages.SamePoints(a.ToString()));
    }

    /// <summary>How much a line rises for each step to the right, or null if it is vertical.</summary>
    public static Rational? Slope(Point a, Point b)
    {
        RequireLine(a, b);
        return a.X == b.X ? null : (b.Y - a.Y) / (b.X - a.X);
    }

    /// <summary>
    /// The whole numbers a, b, c so that the line is a * x + b * y + c = 0.
    /// They have no common factor and the first one that is not 0 is positive, so equal lines give equal numbers.
    /// </summary>
    public static List<BigInteger> LineEquation(Point p, Point q)
    {
        RequireLine(p, q);
        Rational[] exact = [p.Y - q.Y, q.X - p.X, p.X * q.Y - q.X * p.Y];

        // Multiply by the denominators, then divide by what the results have in common
        var denominators = exact.Aggregate(BigInteger.One, (product, value) => product * value.Denominator);
        var whole = exact.Select(value => value.Numerator * (denominators / value.Denominator)).ToList();
        var divisor = whole.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor);
        if (whole.First(value => !value.IsZero).Sign < 0) divisor = -divisor;
        return [.. whole.Select(value => value / divisor)];
    }

    /// <summary>Where the lines a-b and c-d meet, or null if they are parallel or the same.</summary>
    public static Point? LineIntersection(Point a, Point b, Point c, Point d, Action<string>? step)
    {
        RequireLine(a, b);
        RequireLine(c, d);
        step?.Invoke(Steps.Line(a, b, LineEquation(a, b)));
        step?.Invoke(Steps.Line(c, d, LineEquation(c, d)));

        // The point is a + t * (b - a), where t tells how far c and d are on each side of a-b
        var directions = (b.X - a.X) * (d.Y - c.Y) - (b.Y - a.Y) * (d.X - c.X);
        if (directions == Zero)
        {
            step?.Invoke(Steps.SameDirection);
            return null;
        }
        var t = ((c.X - a.X) * (d.Y - c.Y) - (c.Y - a.Y) * (d.X - c.X)) / directions;
        return new Point(a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y));
    }

    // Only for a point known to be on the line a-b
    private static bool IsBetween(Point point, Point a, Point b)
    {
        var (first, last) = a.CompareTo(b) <= 0 ? (a, b) : (b, a);
        return first.CompareTo(point) <= 0 && point.CompareTo(last) <= 0;
    }

    /// <summary>Whether the segments a-b and c-d have at least one point in common, ends included.</summary>
    public static bool SegmentsIntersect(Point a, Point b, Point c, Point d, Action<string>? step)
    {
        var (abc, abd, cda, cdb) = (Orientation(a, b, c), Orientation(a, b, d), Orientation(c, d, a), Orientation(c, d, b));
        step?.Invoke(Steps.Sides(a, b, c, d, abc, abd));
        step?.Invoke(Steps.Sides(c, d, a, b, cda, cdb));

        // Each segment has its ends on different sides of the other
        if (abc * abd < 0 && cda * cdb < 0) return true;

        // Otherwise they can only touch, at an end of one of them
        return (abc == 0 && IsBetween(c, a, b)) || (abd == 0 && IsBetween(d, a, b))
            || (cda == 0 && IsBetween(a, c, d)) || (cdb == 0 && IsBetween(b, c, d));
    }

    /// <summary>The only point that the segments a-b and c-d have in common, or null if there is none, or more than one.</summary>
    public static Point? SegmentIntersection(Point a, Point b, Point c, Point d, Action<string>? step)
    {
        if (!SegmentsIntersect(a, b, c, d, step)) return null;
        var isOnOneLine = Orientation(a, b, c) == 0 && Orientation(a, b, d) == 0 && Orientation(c, d, a) == 0;
        if (!isOnOneLine && a != b && c != d) return LineIntersection(a, b, c, d, null);

        // On one line, or with a segment that is a single point: the common part goes between two ends
        var shared = new[] { a, b }.Where(point => Orientation(c, d, point) == 0 && IsBetween(point, c, d))
            .Concat(new[] { c, d }.Where(point => Orientation(a, b, point) == 0 && IsBetween(point, a, b)))
            .Distinct().ToList();
        return shared.Count == 1 ? shared[0] : null;
    }

    // ---------- Polygons ----------

    /// <summary>The area of a polygon given by its corners in order, in either direction.</summary>
    public static Rational PolygonArea(List<Point> corners, Action<string>? step)
    {
        var doubled = Zero;
        for (var i = 0; i < corners.Count; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Count]);
            doubled += a.X * b.Y - b.X * a.Y;
            step?.Invoke(Steps.Shoelace(a, b, doubled));
        }
        return new Rational(BigInteger.Abs(doubled.Numerator), 2 * doubled.Denominator);
    }

    // All convex hulls give the same result: the corners counterclockwise from the leftmost one
    // (the lowest, if there are several), without points in the middle of a side.

    /// <summary>Andrew's algorithm: the lower side from left to right, then the upper one back.</summary>
    public static List<Point> ConvexHull(List<Point> points, Action<string>? step)
    {
        var sorted = points.Distinct().Order().ToList();
        if (sorted.Count < 3) return sorted;

        var lower = KeepLeftTurns(sorted, step);
        var upper = KeepLeftTurns(Enumerable.Reverse(sorted), step);

        // Each side ends where the other begins
        return [.. lower.SkipLast(1), .. upper.SkipLast(1)];
    }

    /// <summary>Graham's algorithm: goes around the first corner, by angle.</summary>
    public static List<Point> Graham(List<Point> points, Action<string>? step)
    {
        var distinct = points.Distinct().ToList();
        if (distinct.Count < 3) return [.. distinct.Order()];

        // Seen from the leftmost point, all others are within half a turn, so turns give the order.
        // On the same line, the nearest comes first.
        var start = distinct.Min()!;
        var others = distinct.Where(point => point != start).ToList();
        others.Sort((a, b) =>
        {
            var turn = Orientation(start, b, a);
            return turn != 0 ? turn : SquaredDistance(start, a).CompareTo(SquaredDistance(start, b));
        });
        step?.Invoke(Steps.ByAngle(start, others));
        return KeepLeftTurns([start, .. others], step);
    }

    // Drops the points where the path does not turn left
    private static List<Point> KeepLeftTurns(IEnumerable<Point> path, Action<string>? step)
    {
        var kept = new List<Point>();
        foreach (var point in path)
        {
            while (kept.Count >= 2 && Orientation(kept[^2], kept[^1], point) <= 0)
            {
                step?.Invoke(Steps.DropPoint(kept[^1], point));
                kept.RemoveAt(kept.Count - 1);
            }
            kept.Add(point);
            step?.Invoke(Steps.AddPoint(point, kept));
        }
        return kept;
    }

    /// <summary>Jarvis's algorithm: wraps the points like a gift, corner by corner.</summary>
    public static List<Point> Jarvis(List<Point> points, Action<string>? step)
    {
        var distinct = points.Distinct().Order().ToList();
        if (distinct.Count < 3) return distinct;

        var hull = new List<Point>();
        var current = distinct[0];
        do
        {
            hull.Add(current);

            // The next corner has nothing on its right. On the same line, take the farthest.
            var next = distinct.First(point => point != current);
            foreach (var point in distinct)
            {
                if (point == current) continue;
                var turn = Orientation(current, next, point);
                var isFarther = turn == 0 && SquaredDistance(current, point).CompareTo(SquaredDistance(current, next)) > 0;
                if (turn < 0 || isFarther) next = point;
            }
            step?.Invoke(Steps.NextCorner(current, next));
            current = next;
        } while (current != distinct[0]);
        return hull;
    }
}
