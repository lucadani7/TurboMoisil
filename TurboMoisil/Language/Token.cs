namespace TurboMoisil.Language;

/// <param name="Text">The source text. For string literals, the value without quotes and with escapes resolved.</param>
/// <param name="Line">Starts at 1.</param>
/// <param name="Column">Starts at 1.</param>
public sealed record Token(TokenType Type, string Text, int Line, int Column);
