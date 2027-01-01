namespace TurboMoisil.Symbolic;

/// <summary>The limits that are learned by heart, before derivatives: sin(u)/u goes to 1 when u goes to 0, and the others like it.</summary>
internal static class KnownLimits
{
    /// <summary>The function divided by Simple goes to Limit, if Small goes to 0.</summary>
    public sealed record Known(Formula Simple, Formula Limit, Formula Small);

    /// <summary>Null if the function is not one of those known.</summary>
    /// <param name="function">For example sin(3*x), or e**x - 1.</param>
    /// <param name="depends">Whether a formula has the symbol of the limit.</param>
    public static Known? Find(Formula function, Func<Formula, bool> depends)
    {
        switch (function)
        {
            case FunctionCall { Name: "sin" or "tan" or "arcsin" or "arctan", Argument: var argument }:
                return new Known(argument, Number.One, argument);
            case FunctionCall { Name: "ln", Argument: var argument }: // ln(1 + u)/u
                var rest = Simplifier.Expand(Algebra.Subtract(argument, Number.One));
                return new Known(rest, Number.One, rest);
            case Sum { Terms.Count: 2 } sum when sum.Terms.FirstOrDefault(term => term is Number) is Number number:
                // Something minus 1, times a number
                var (coefficient, inside) = Algebra.SplitCoefficient(sum.Terms.First(term => term is not Number));
                if (inside is null || !Algebra.Add(coefficient, number).Equals(Number.Zero)) return null;
                return Times(inside switch
                {
                    FunctionCall { Name: "cos", Argument: var angle } => new Known(Algebra.Multiply(angle, angle), Algebra.Negate(Number.Half), angle),
                    Power power when !depends(power.Base) => new Known(power.Exponent, Functions.Ln(power.Base), power.Exponent),
                    Power { Exponent: Number { Integer: null } exponent } power when Simplifier.Expand(Algebra.Subtract(power.Base, Number.One)) is var change => new Known(change, exponent, change),
                    _ => null
                }, coefficient);
            default:
                return null;
        }
    }

    private static Known? Times(Known? known, Number coefficient) => known is null ? null : known with { Limit = Algebra.Multiply(coefficient, known.Limit) };
}
