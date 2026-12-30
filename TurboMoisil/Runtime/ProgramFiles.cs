using System.Text;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>
/// The files that a program reads and writes. They are only in its own folder, so that a program from somebody else
/// cannot look at other documents, or change them.
/// </summary>
/// <param name="folder">The folder of the program, or null when it has none.</param>
public sealed class ProgramFiles(string? folder) : IDisposable
{
    private const long MaxSize = 200_000_000;
    private const int BufferSize = 1 << 16;
    private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(0.5);

    // Only data. A program must not write another program, or a file that the system can run.
    private static readonly string[] Writable = [".txt", ".out", ".in", ".ok", ".dat", ".csv", ".tsv", ".log", ".md"];

    // Windows and Mac usually see A.txt and a.txt as the same file
    private static readonly StringComparer Names = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    private readonly Lock _lock = new();
    private readonly Dictionary<string, StreamWriter> _open = new(Names); // by the whole path
    private readonly Dictionary<string, StreamWriter> _writers = []; // by the name in the program, which is faster to find
    private Timer? _timer;

    // The first printTo makes a new file, and the next ones add to it
    private readonly HashSet<string> _started = new(Names);

    /// <summary>For programs that have no folder.</summary>
    public static ProgramFiles None => new(null);

    public bool Exists(string name) => File.Exists(Find(name));

    public InputReader Open(string name) => new(new StringReader(ReadText(name)), source: name);

    public List<object?> ReadLines(string name)
    {
        var lines = new List<object?>();
        using var reader = new StringReader(ReadText(name));
        while (reader.ReadLine() is { } line) lines.Add(line);
        return lines;
    }

    /// <summary>Adds a line. If the file does not exist, it is created, and an older one is written again from the beginning.</summary>
    public void Write(string name, string line)
    {
        lock (_lock)
        {
            try
            {
                if (!_writers.TryGetValue(name, out var writer))
                {
                    writer = OpenForWriting(name);
                    _writers.Add(name, writer);
                }
                writer.WriteLine(line);
                _timer ??= new Timer(_ => Save(), null, SaveEvery, SaveEvery);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                throw new RuntimeException(Messages.CannotWrite(name));
            }
        }
    }

    private StreamWriter OpenForWriting(string name)
    {
        var path = Find(name);
        if (_open.TryGetValue(path, out var writer)) return writer; // the same file, with its name written in another way
        if (!Writable.Contains(Path.GetExtension(path).ToLowerInvariant())) throw new RuntimeException(Messages.NotWritable(name, Writable));
        if (Directory.Exists(path)) throw new RuntimeException(Messages.IsFolder(name));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        writer = new StreamWriter(path, append: !_started.Add(path), new UTF8Encoding(false), BufferSize) { NewLine = "\n" };
        _open.Add(path, writer);
        return writer;
    }

    // Writing each line at once on the disk would be slow. This way, a program that is stopped loses at most the last moment.
    private void Save()
    {
        lock (_lock)
        {
            try
            {
                foreach (var writer in _open.Values) writer.Flush();
            }
            catch (IOException)
            {
                // The next line, or the end of the program, finds the same problem and can explain it
            }
        }
    }

    /// <summary>Writes what is left and closes the files.</summary>
    public void Dispose()
    {
        lock (_lock)
        {
            _timer?.Dispose();
            _timer = null;
            var writers = _open.Values.ToList();
            _open.Clear();
            _writers.Clear();
            foreach (var writer in writers) writer.Dispose();
        }
    }

    private void CloseForReading(string path)
    {
        lock (_lock)
        {
            if (!_open.Remove(path, out var writer)) return;
            foreach (var name in _writers.Where(pair => pair.Value == writer).Select(pair => pair.Key).ToList()) _writers.Remove(name);
            writer.Dispose();
        }
    }

    private string ReadText(string name)
    {
        var path = Find(name);
        // Windows does not open a file for reading while it is written
        CloseForReading(path);
        if (Directory.Exists(path)) throw new RuntimeException(Messages.IsFolder(name));
        if (!File.Exists(path)) throw new RuntimeException(Messages.NoFile(name, folder!, FindSimilar(path)));
        try
        {
            if (new FileInfo(path).Length > MaxSize) throw new RuntimeException(Messages.FileTooLarge(name));
            // The whole text is read now, so the program can also write in the same file later
            using var reader = new StreamReader(path, new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
            var text = reader.ReadToEnd();
            return text.Contains('\0') ? throw new RuntimeException(Messages.NotTextFile(name)) : text;
        }
        catch (DecoderFallbackException)
        {
            throw new RuntimeException(Messages.NotTextFile(name));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new RuntimeException(Messages.CannotRead(name));
        }
    }

    // The whole path of a file from the folder of the program
    private string Find(string name)
    {
        if (folder is null) throw new RuntimeException(Messages.NoProgramFolder);
        if (string.IsNullOrWhiteSpace(name)) throw new RuntimeException(Messages.EmptyFileName);

        // Both signs separate folders, so that a program from Windows also works on Mac and Linux
        var parts = name.Replace('\\', '/').Split('/');
        if (parts.Any(part => part is "" or "." or "..") || name.Contains(':')) throw new RuntimeException(Messages.OutsideFolder(name));
        // Hidden files have settings, also of the programs that work in this folder
        if (parts.Any(part => part.StartsWith('.'))) throw new RuntimeException(Messages.HiddenFile(name));
        if (parts.Any(part => part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) throw new RuntimeException(Messages.InvalidFileName(name));

        var path = Path.GetFullPath(folder);
        var inside = Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
        foreach (var part in parts)
        {
            path = Path.Combine(path, part);
            // A link can lead to any other place
            if (new FileInfo(path).LinkTarget is not null) throw new RuntimeException(Messages.OutsideFolder(name));
        }
        // Windows has names, like NUL, which are not files
        return Path.GetFullPath(path).StartsWith(inside, StringComparison.Ordinal) ? path : throw new RuntimeException(Messages.InvalidFileName(name));
    }

    private static IReadOnlyList<string> FindSimilar(string path)
    {
        var place = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(place)) return [];
        try
        {
            var wanted = Path.GetFileName(path);
            var names = Directory.EnumerateFiles(place).Select(file => Path.GetFileName(file)).Where(file => !file.StartsWith('.')).ToList();
            // When the system hides the ends of the names, it is easy to save bac.txt.txt
            var longer = names.Where(file => file.StartsWith(wanted + ".", StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
            return longer.Count > 0 ? longer : SimilarNames.Find(wanted, names);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
