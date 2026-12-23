namespace TurboMoisil.Language;

/// <summary>
/// A piece of the source text. For string literals, the text is the value without quotes and with escapes resolved.
/// Lines and columns start at 1.
/// </summary>
public sealed record Token(TokenType Type, string Text, int Line, int Column);
