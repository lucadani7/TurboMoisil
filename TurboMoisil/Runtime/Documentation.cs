using System.ComponentModel;
using System.Diagnostics;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>The documentation from GitHub, shown in the browser.</summary>
public static class Documentation
{
    // The only address that is ever opened. A program cannot choose another one.
    private const string Address = "https://github.com/lucadani7/TurboMoisil/tree/main/docs";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Opens the browser and returns a message with the address.</summary>
    public static string Open()
    {
        RequirePage();
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(Address) { UseShellExecute = true });
        }
        catch (Exception error) when (error is Win32Exception or PlatformNotSupportedException)
        {
            throw new RuntimeException(Messages.NoBrowser(Address));
        }
        return Messages.DocumentationOpened(Address);
    }

    // Asks only whether the page exists, without downloading it
    private static void RequirePage()
    {
        try
        {
            using var client = new HttpClient();
            client.Timeout = Patience;
            using var response = client.Send(new HttpRequestMessage(HttpMethod.Head, Address));
            if (!response.IsSuccessStatusCode) throw new RuntimeException(Messages.NoDocumentation(Address));
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            throw new RuntimeException(Messages.NoConnection(Address));
        }
    }
}
