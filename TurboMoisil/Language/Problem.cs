using System.Text.Json.Serialization;

namespace TurboMoisil.Language;

/// <summary>Something wrong found without running the program. A warning does not stop it.</summary>
public sealed record Problem(int Line, int Column, string Message, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IsWarning = false);
