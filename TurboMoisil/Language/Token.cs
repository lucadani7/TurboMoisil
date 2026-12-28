namespace TurboMoisil.Language;

/// <summary>
/// A piece of the source text. For string literals, the text is the value without quotes and with escapes resolved.
/// Lines and columns start at 1.
/// </summary>
public sealed record Token(TokenType Type, string Text, int Line, int Column)
{
    /// <summary>The comment written after the token before this one, on the same line.</summary>
    public Comment? CommentBefore { get; init; }

    /// <summary>The place right after the token.</summary>
    public int EndLine { get; init; }
    public int EndColumn { get; init; }
}

/// <summary>The text after //, and the place of the //.</summary>
public sealed record Comment(string Text, int Line, int Column);
