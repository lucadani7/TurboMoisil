using System.Numerics;
using TurboMoisil.Algorithms;

namespace TurboMoisil.Symbolic;

internal sealed partial class Solver
{
    // Solutions with cube roots are long, and a calculation that continues with them could take too long.
    // So only those who show the solutions ask for them.
    private bool FindsCubics { get; init; }

    // A polynomial of degree 3 without rational roots, so all its roots are different
    private List<Formula> SolveCubic(BigInteger[] f)
    {
        var (a, b, c, d) = (Number.Of(f[3]), Number.Of(f[2]), Number.Of(f[1]), Number.Of(f[0]));

        // x = y - b / (3*a) makes y**2 disappear: y**3 + p*y + q
        var shift = Algebra.Divide(b, Times(3, a));
        var p = Simplifier.Expand(Algebra.Subtract(Algebra.Divide(c, a), Times(3, shift, shift)));
        var q = Simplifier.Expand(Algebra.Add([Times(2, shift, shift, shift), Algebra.Negate(Algebra.Divide(Algebra.Multiply(shift, c), a)), Algebra.Divide(d, a)]));
        var y = _symbol;
        if (shift is not Number { IsZero: true })
        {
            y = NewUnknown(Univariate.ToFormula(f, _symbol));
            _step?.Invoke(Steps.WithoutSquare(_symbol, Algebra.Subtract(y, shift), Univariate.ToFormula([q, p, Number.Zero, Number.One], y)));
        }

        var halfQ = Algebra.Divide(q, Number.Of(2));
        var thirdP = Algebra.Divide(p, Number.Of(3));
        var discriminant = Simplifier.Expand(Algebra.Add(Algebra.Multiply(halfQ, halfQ), Algebra.Multiply(thirdP, thirdP, thirdP)));
        _step?.Invoke(Steps.CubicDiscriminant(p, q, discriminant));

        var roots = Evaluator.Sign(discriminant) < 0 ? ThreeRealRoots(thirdP, halfQ, y) : OneRealRoot(halfQ, discriminant, y);
        return Solved(roots.ConvertAll(root => Simplifier.Expand(Algebra.Subtract(root, shift))));
    }

    // The formula of Cardano: the sum of two cube roots
    private List<Formula> OneRealRoot(Formula halfQ, Formula discriminant, Symbol y)
    {
        var root = Algebra.SquareRoot(discriminant);
        var u = CubeRoot(Algebra.Subtract(root, halfQ));
        var v = CubeRoot(Algebra.Negate(Algebra.Add(root, halfQ)));
        var sum = Algebra.Add(u, v);
        _step?.Invoke(Steps.Cardano(y, sum));
        if (!IsComplex) return [sum];

        // The others are at 120 degrees
        var middle = Algebra.Multiply(new Number(new Runtime.Rational(-1, 2)), sum);
        var height = Algebra.Multiply(Number.Half, Algebra.SquareRoot(Number.Of(3)), Algebra.Subtract(u, v), Constant.I);
        return [sum, Algebra.Subtract(middle, height), Algebra.Add(middle, height)];
    }

    private static Formula CubeRoot(Formula value)
    {
        value = Simplifier.Expand(value);
        var third = new Number(new Runtime.Rational(1, 3));
        return Evaluator.Sign(value) < 0
            ? Algebra.Negate(Algebra.Raise(Simplifier.Expand(Algebra.Negate(value)), third))
            : Algebra.Raise(value, third);
    }

    // Cardano's formula would need complex numbers here, although the roots are real. The one of Viete uses an angle:
    // y = r * cos(t) becomes cos(3*t) = -q/2 / sqrt(-(p/3)**3)
    private List<Formula> ThreeRealRoots(Formula thirdP, Formula halfQ, Symbol y)
    {
        var size = Algebra.SquareRoot(Simplifier.Expand(Algebra.Negate(thirdP)));
        var cosine = Simplifier.Expand(Algebra.Negate(Algebra.Divide(halfQ, Algebra.Raise(size, Number.Of(3)))));
        var angle = Functions.Apply("arccos", cosine);
        _step?.Invoke(Steps.ThreeRoots(y, Times(2, size), cosine));
        return [.. Enumerable.Range(0, 3).Select(k =>
        {
            var turn = Algebra.Multiply(new Number(new Runtime.Rational(2 * k, 3)), Constant.Pi);
            var part = Simplifier.Expand(Algebra.Subtract(Algebra.Divide(angle, Number.Of(3)), turn));
            return Times(2, size, Functions.Apply("cos", part));
        })];
    }

    private static Formula Times(int number, params Formula[] factors) => Algebra.Multiply([Number.Of(number), .. factors]);
}
