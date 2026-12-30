using TurboMoisil.Language;
using TurboMoisil.Logic;

namespace TurboMoisil.Runtime;

/// <summary>
/// The three values of the logic of Lukasiewicz and Moisil, from the smallest. The number of each is twice its value
/// in their books, where possible is 1/2.
/// </summary>
public enum Lukamoi
{
    False,
    Possible,
    True
}

public static class LukamoiLogic
{
    /// <summary>From a lukamoi, or from a bool, which has only two of the values.</summary>
    public static Lukamoi From(object? value) => value is bool known ? (known ? Lukamoi.True : Lukamoi.False) : (Lukamoi)value!;

    public static string ToText(Lukamoi value) => value switch
    {
        Lukamoi.True => "true",
        Lukamoi.False => "false",
        _ => Words.Possible
    };

    public static Lukamoi Not(Lukamoi a) => Lukamoi.True - (int)a;
    public static Lukamoi And(Lukamoi a, Lukamoi b) => a < b ? a : b;
    public static Lukamoi Or(Lukamoi a, Lukamoi b) => a > b ? a : b;

    public static Lukamoi Combine(Connective connective, Lukamoi a, Lukamoi b) => connective switch
    {
        Connective.And => And(a, b),
        Connective.Or => Or(a, b),
        Connective.Implies => Implies(a, b),
        _ => And(Implies(a, b), Implies(b, a))
    };

    /// <summary>The implication of Lukasiewicz: false only as much as b is below a.</summary>
    public static Lukamoi Implies(Lukamoi a, Lukamoi b) => a <= b ? Lukamoi.True : Lukamoi.True - (a - b);
}
