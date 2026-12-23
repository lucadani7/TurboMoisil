namespace TurboMoisil.Tests;

public class GeometryTests
{
    private const int Rounds = 200;

    private readonly Random _random = new(1906);

    [Theory]
    [InlineData("point(1, div(2, 4))", "(1, 1/2)")]
    [InlineData("point(1, 2) == point(div(2, 2), 2)", "true")]
    [InlineData("getX(point(3, 4)) - getY(point(3, 4))", "-1")]
    [InlineData("squaredDistance(point(0, 0), point(3, 4))", "25")]
    [InlineData("orientation(point(0, 0), point(1, 0), point(1, 1))", "1")]
    [InlineData("orientation(point(0, 0), point(1, 0), point(1, -1))", "-1")]
    [InlineData("orientation(point(0, 0), point(4, 7), point(div(1, 3), div(7, 12)))", "0")]
    [InlineData("slope(point(0, 0), point(2, 1))", "1/2")]
    [InlineData("slope(point(1, 0), point(1, 5))", "null")]
    [InlineData("lineEquation(point(0, 5), point(5, 0))", "[1, 1, -5]")]
    [InlineData("lineEquation(point(5, 0), point(0, 5))", "[1, 1, -5]")]
    [InlineData("lineIntersection(point(0, 0), point(4, 7), point(0, 5), point(5, 0))", "(20/11, 35/11)")]
    [InlineData("lineIntersection(point(0, 0), point(1, 1), point(0, 1), point(1, 2))", "null")]
    [InlineData("segmentsIntersect(point(0, 0), point(1, 1), point(2, 2), point(3, 3))", "false")]
    [InlineData("segmentsIntersect(point(0, 0), point(2, 2), point(1, 1), point(1, 5))", "true")]
    [InlineData("segmentsIntersect(point(0, 0), point(2, 0), point(3, -1), point(3, 1))", "false")]
    [InlineData("segmentIntersection(point(0, 0), point(2, 2), point(0, 2), point(2, 0))", "(1, 1)")]
    [InlineData("segmentIntersection(point(0, 0), point(1, 1), point(1, 1), point(2, 2))", "(1, 1)")]
    [InlineData("segmentIntersection(point(0, 0), point(2, 2), point(1, 1), point(3, 3))", "null")]
    [InlineData("segmentIntersection(point(1, 1), point(1, 1), point(0, 0), point(2, 2))", "(1, 1)")]
    [InlineData("polygonArea([point(0, 0), point(4, 0), point(4, 3)])", "6")]
    [InlineData("polygonArea([])", "0")]
    [InlineData("convexHull([point(0, 0), point(1, 1), point(2, 2)])", "[(0, 0), (2, 2)]")]
    [InlineData("convexHull([point(1, 1), point(1, 1)])", "[(1, 1)]")]
    public void Gives_known_results(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    // Few different coordinates, so that many points are equal or on the same line
    private (int X, int Y)[] RandomPoints(int count) =>
        [.. Enumerable.Range(0, count).Select(_ => (_random.Next(6), _random.Next(6)))];

    private static string Code((int X, int Y) point) => $"point({point.X}, {point.Y})";
    private static string Code(IEnumerable<(int X, int Y)> points) => Moi.List(points.Select(Code));

    private static int Turn((int X, int Y) a, (int X, int Y) b, (int X, int Y) c) =>
        Math.Sign((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X));

    private static bool IsInside((int X, int Y) point, (int X, int Y) a, (int X, int Y) b, (int X, int Y) c)
    {
        int[] turns = [Turn(a, b, point), Turn(b, c, point), Turn(c, a, point)];
        return Turn(a, b, c) != 0 && (turns.All(turn => turn >= 0) || turns.All(turn => turn <= 0));
    }

    private static bool IsBetween((int X, int Y) point, (int X, int Y) a, (int X, int Y) b) => Turn(a, b, point) == 0
        && Math.Min(a.X, b.X) <= point.X && point.X <= Math.Max(a.X, b.X)
        && Math.Min(a.Y, b.Y) <= point.Y && point.Y <= Math.Max(a.Y, b.Y);

    [Fact]
    public void Finds_the_convex_hull()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var points = RandomPoints(_random.Next(9));
            var hull = Moi.Eval($"convexHull({Code(points)})");
            Assert.Equal(hull, Moi.Eval($"graham({Code(points)})"));
            Assert.Equal(hull, Moi.Eval($"jarvis({Code(points)})"));

            // A corner is a point that is not between two others, nor inside a triangle of others
            var corners = points.Distinct().Where(point =>
            {
                var others = points.Where(other => other != point).ToList();
                return !others.Any(a => others.Any(b => IsBetween(point, a, b) || others.Any(c => IsInside(point, a, b, c))));
            });
            var found = hull.Trim('[', ']').Split("), ", StringSplitOptions.RemoveEmptyEntries).Select(text => text.TrimEnd(')') + ")");
            Assert.Equal(corners.Select(point => $"({point.X}, {point.Y})").Order(), found.Order());
        }
    }

    [Fact]
    public void Area_follows_the_theorem_of_Pick()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var triangle = RandomPoints(3);
            var (a, b, c) = (triangle[0], triangle[1], triangle[2]);
            if (Turn(a, b, c) == 0) continue;

            // Area = inside + border / 2 - 1, counting points with whole coordinates
            var all = Enumerable.Range(0, 36).Select(i => (i / 6, i % 6)).Where(point => IsInside(point, a, b, c)).ToList();
            var border = all.Count(point => IsBetween(point, a, b) || IsBetween(point, b, c) || IsBetween(point, c, a));
            Assert.Equal(
                Moi.Eval($"div({2 * (all.Count - border) + border - 2}, 2)"),
                Moi.Eval($"polygonArea({Code(triangle)})"));
        }
    }

    [Fact]
    public void Intersections_are_on_both_segments()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var ends = RandomPoints(4);
            var segments = string.Join(", ", ends.Select(Code));
            var intersection = Moi.Eval($"segmentIntersection({segments})");
            if (intersection == "null") continue;

            Assert.Equal("true", Moi.Eval($"segmentsIntersect({segments})"));
            var point = Moi.Run(
                $"point? p = segmentIntersection({segments}); if (p != null) {{ "
                + $"print(orientation({Code(ends[0])}, {Code(ends[1])}, p), orientation({Code(ends[2])}, {Code(ends[3])}, p)); }}");
            Assert.Equal("0 0", point);
        }
    }

    [Fact]
    public void Segments_intersect_when_a_common_point_exists()
    {
        for (var round = 0; round < Rounds; round++)
        {
            // Every point of a horizontal and a vertical segment with whole ends can be tried
            var points = RandomPoints(4);
            var (a, b) = (points[0], (points[1].X, points[0].Y));
            var (c, d) = (points[2], (points[2].X, points[3].Y));
            var expected = IsBetween((c.X, a.Y), a, b) && IsBetween((c.X, a.Y), c, d);
            Assert.Equal(expected ? "true" : "false", Moi.Eval($"segmentsIntersect({Code([a, b, c, d]).Trim('[', ']')})"));
        }
    }
}
