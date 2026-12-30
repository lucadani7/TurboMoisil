using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

/// <summary>A folder for the files of one program. It is made only when something is written in it, and then deleted.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"moisil-{Guid.NewGuid():N}");
    public ProgramFiles Files { get; }

    public TemporaryFolder() => Files = new ProgramFiles(Path);

    public void Dispose()
    {
        Files.Dispose();
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}
