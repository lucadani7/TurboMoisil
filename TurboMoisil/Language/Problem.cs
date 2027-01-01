using System.Text.Json.Serialization;

namespace TurboMoisil.Language;

/// <summary>Something wrong found without running the program. A warning does not stop it.</summary>
public sealed record Problem(int Line, int Column, string Message, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IsWarning = false)
{
    /// <summary>The line that the message compares with, if there is one. The editor finds it in the message.</summary>
    [JsonIgnore]
    public (int Line, int Column)? Earlier { get; init; }
}
