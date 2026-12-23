namespace TurboMoisil.Symbolic;

/// <summary>Where the solutions of an equation are searched: N, Z, Q, R or C. N contains 0.</summary>
public sealed record NumberSet
{
    public static readonly NumberSet Natural = new("N");
    public static readonly NumberSet Integer = new("Z");
    public static readonly NumberSet Rational = new("Q");
    public static readonly NumberSet Real = new("R");
    public static readonly NumberSet Complex = new("C");

    private NumberSet(string name) => Name = name;

    public string Name { get; }

    /// <summary>The set with this name, or null if there is none.</summary>
    public static NumberSet? Named(string name) => name switch
    {
        "N" => Natural,
        "Z" => Integer,
        "Q" => Rational,
        "R" => Real,
        "C" => Complex,
        _ => null
    };

    public override string ToString() => Name;
}
