using TurboMoisil.Algorithms;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Finds derivatives, and names the rule used at each step.</summary>
internal sealed class Differentiator(Symbol variable, Action<string>? step)
{
    /// <summary>The derivative with respect to the variable.</summary>
    public static Formula Differentiate(Formula formula, Symbol variable, Action<string>? step)
    {
        var differentiator = new Differentiator(variable, step);
        var derivative = differentiator.Find(formula);
        var result = Simplifier.Simplify(derivative);
        if (!result.Equals(derivative)) step?.Invoke(Steps.Simplified(result));
        if (step is not null) differentiator.ExplainCorners(formula, result, step);
        return result;
    }

    // abs(x) has no derivative at 0, but x*abs(x) has
    private void ExplainCorners(Formula formula, Formula derivative, Action<string> explain)
    {
        foreach (var (function, corner) in _corners.DistinctBy(item => item.Corner.Key))
        {
            if (ValueAt(formula, corner) is null) continue;
            explain(ValueAt(derivative, corner) is { } value
                ? Steps.NoCorner(function, variable, corner, formula, value)
                : Steps.Corner(function, variable, corner));
        }

        Formula? ValueAt(Formula function, Formula point)
        {
            try
            {
                return Simplifier.Substitute(function, variable.Name, point);
            }
            catch (RuntimeException)
            {
                return null;
            }
        }
    }

    private readonly List<(Formula Function, Formula Corner)> _corners = [];

    private bool IsConstant(Formula formula) => !formula.Contains(part => part.Equals(variable));

    private Formula Find(Formula formula)
    {
        if (IsConstant(formula)) return Number.Zero;
        switch (formula)
        {
            case Symbol:
                return Number.One;
            case Sum sum:
                return Explain("sum", formula, Algebra.Add([.. sum.Terms.Select(Find)]));
            case Product product:
                return FindForProduct(product);
            case Power power:
                return FindForPower(power);
            case UnknownFunction function:
                return Algebra.Multiply(function.Derivative(1), Find(function.Argument));
            default:
                return FindForFunction((FunctionCall)formula);
        }
    }

    private Formula FindForProduct(Product product)
    {
        var constants = product.Parts.Where(IsConstant).ToList();
        var rest = product.Factors.Where(factor => !IsConstant(factor)).ToList();
        var constant = Algebra.Multiply(constants);
        if (!constant.Equals(Number.One))
        {
            var changing = Algebra.Multiply(rest);
            var result = Algebra.Multiply(constant, Find(changing));
            return changing is Symbol ? result : Explain("constant factor", product, result);
        }

        var below = rest.Where(factor => factor is Power { Exponent: Number { Sign: < 0 } }).ToList();
        if (below.Count <= 0 || below.Count >= rest.Count)
            return Explain(below.Count > 0 ? "power" : "product", product, Algebra.Add([
                .. rest.Select(factor =>
                    Algebra.Multiply([Find(factor), .. rest.Where(other => !ReferenceEquals(other, factor))]))
            ]));
        // (u/v)' = (u'*v - u*v') / v**2
        var u = Algebra.Multiply(rest.Except(below));
        var v = Algebra.Raise(Algebra.Multiply(below), Number.MinusOne);
        var top = Algebra.Subtract(Algebra.Multiply(Find(u), v), Algebra.Multiply(u, Find(v)));
        return Explain("quotient", product, Algebra.Divide(Simplifier.Simplify(top), Algebra.Raise(v, Number.Of(2))));

        // (u*v)' = u'*v + u*v'
    }

    private Formula FindForPower(Power power)
    {
        if (AbsoluteValue.Find(power) is { Exponent: 1, Inside: var inside })
        {
            // abs(u)' = u/abs(u) * u'
            if (AbsoluteValue.CornerOf(inside, variable) is { } corner) _corners.Add((power, corner));
            var result = Algebra.Multiply(inside, Algebra.Raise(power, Number.MinusOne), Find(inside));
            step?.Invoke(Steps.AbsoluteDerivative(power, inside, result));
            return result;
        }
        if (IsConstant(power.Exponent))
        {
            // (u**n)' = n * u**(n - 1) * u'
            var outer = Algebra.Multiply(
                power.Exponent, Algebra.Raise(power.Base, Algebra.Subtract(power.Exponent, Number.One)));
            return Explain(power.Base is Symbol ? "power" : "chain", power, Algebra.Multiply(outer, Find(power.Base)));
        }
        if (IsConstant(power.Base))
        {
            // (a**u)' = a**u * ln(a) * u'
            var result = Algebra.Multiply(power, Functions.Ln(power.Base), Find(power.Exponent));
            return Explain(power.Exponent is Symbol ? "exponential" : "chain", power, result);
        }

        // u**v is e**(v*ln(u))
        var exponent = Algebra.Multiply(power.Exponent, Functions.Ln(power.Base));
        return Explain("logarithm", power, Algebra.Multiply(power, Find(exponent)));
    }

    private Formula FindForFunction(FunctionCall call)
    {
        var argument = call.Argument;
        var outer = call.Name switch
        {
            "ln" => Algebra.Raise(argument, Number.MinusOne),
            "sin" => Functions.Apply("cos", argument),
            "cos" => Algebra.Negate(Functions.Apply("sin", argument)),
            "tan" => Algebra.Raise(Functions.Apply("cos", argument), Number.Of(-2)),
            "arcsin" => Algebra.Raise(OneMinusSquare(argument), Algebra.Negate(Number.Half)),
            "arccos" => Algebra.Negate(Algebra.Raise(OneMinusSquare(argument), Algebra.Negate(Number.Half))),
            _ => Algebra.Raise(Algebra.Add(Number.One, Algebra.Multiply(argument, argument)), Number.MinusOne) // arctan
        };
        return Explain(argument is Symbol ? call.Name : "chain", call, Algebra.Multiply(outer, Find(argument)));
    }

    private static Formula OneMinusSquare(Formula argument) => Algebra.Subtract(Number.One, Algebra.Multiply(argument, argument));

    private Formula Explain(string rule, Formula formula, Formula derivative)
    {
        step?.Invoke(Steps.Derivative(rule, formula, derivative));
        return derivative;
    }
}
