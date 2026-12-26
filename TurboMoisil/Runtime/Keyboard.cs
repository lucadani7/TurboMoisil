namespace TurboMoisil.Runtime;

/// <summary>What an interactive program needs from the terminal.</summary>
public static class Keyboard
{
    /// <summary>
    /// Waits for a key, without showing it. A key that writes something gives that character,
    /// and the others have names: enter, escape, backspace, up, down, left, right.
    /// </summary>
    public static string ReadKey()
    {
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            switch (key.Key)
            {
                case ConsoleKey.Enter: return "enter";
                case ConsoleKey.Escape: return "escape";
                case ConsoleKey.Backspace: return "backspace";
                case ConsoleKey.UpArrow: return "up";
                case ConsoleKey.DownArrow: return "down";
                case ConsoleKey.LeftArrow: return "left";
                case ConsoleKey.RightArrow: return "right";
            }
            if (!char.IsControl(key.KeyChar)) return key.KeyChar.ToString();
        }
    }

    /// <summary>Does nothing when the output goes to a file or to another program.</summary>
    public static void ClearScreen()
    {
        if (!Console.IsOutputRedirected) Console.Clear();
    }
}
