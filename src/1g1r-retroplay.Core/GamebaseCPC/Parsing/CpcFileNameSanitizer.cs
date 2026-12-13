namespace _1g1r_retroplay.Core.GamebaseCPC.Parsing;

/// <summary>
/// Makes a GameBase name safe to use as a Windows folder or file name.
/// </summary>
/// <remarks>
/// GameBase already stores a sanitised <c>Filename</c>, so this is only needed when the pipeline invents a name
/// of its own - the folder that holds a multi-media set. The rules match what the database itself does:
/// <c>?</c> is dropped, <c>*</c> and the reserved punctuation become <c>-</c>, and <c>/</c> becomes a space.
/// </remarks>
public static class CpcFileNameSanitizer
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    public static string Sanitize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "_";
        }

        char[] buffer = new char[name.Length];
        int length = 0;
        bool pendingSpace = false;

        foreach (char character in name)
        {
            switch (character)
            {
                case '?':
                    continue;

                case '/':
                case '\t':
                case '\r':
                case '\n':
                    pendingSpace = length > 0;
                    continue;

                case ':':
                case '"':
                case '<':
                case '>':
                case '|':
                case '\\':
                case '*':
                    buffer[length++] = '-';
                    pendingSpace = false;
                    continue;

                default:
                    if (char.IsWhiteSpace(character))
                    {
                        pendingSpace = length > 0;
                        continue;
                    }

                    if (pendingSpace)
                    {
                        buffer[length++] = ' ';
                        pendingSpace = false;
                    }

                    buffer[length++] = character;
                    continue;
            }
        }

        string result = new string(buffer[..length]).Trim().TrimEnd('.');

        if (result.Length == 0)
        {
            return "_";
        }

        return ReservedNames.Contains(result) ? "_" + result : result;
    }
}
