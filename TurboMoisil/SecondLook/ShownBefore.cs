using System.Security.Cryptography;
using System.Text;

namespace TurboMoisil.SecondLook;

/// <summary>
/// Remembers for which programs something was shown, so that it appears only once, whatever is typed next time.
/// After a program changes, only something new appears. In the file there are only codes, not the texts.
/// </summary>
public sealed class ShownBefore(string file)
{
    private const int MaxLines = 2000;

    public static ShownBefore Default => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "moisil", "shown.txt"));

    /// <summary>Whether something was already shown for this program, and it did not change since then.</summary>
    public bool Contains(string program, string source) => Read().Contains(Encode(program, source));

    /// <summary>Remembers what is shown for a program. Returns false if the same lines were shown before its last changes.</summary>
    public bool Add(string program, string source, IEnumerable<string> lines)
    {
        var known = Read();
        string[] codes = [Encode(program, source), Encode(program, string.Join("\n", lines))];
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllLines(file, known.Union(codes).TakeLast(MaxLines));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // It is only shown again next time
        }
        return !known.Contains(codes[1]);
    }

    private string[] Read()
    {
        try
        {
            return File.Exists(file) ? File.ReadAllLines(file) : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string Encode(string program, string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Path.GetFullPath(program)}\n{text}")));
}
