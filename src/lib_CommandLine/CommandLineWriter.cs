using System.Globalization;
using System.Text;

namespace CommandLine;

/// <summary>Writes options so that <see cref="CommandLineSplitter"/> / Windows and <see cref="CommandLineParser"/> read the same values again.</summary>
public static class CommandLineWriter
{
    /// <summary>Characters besides blanks that put a value in quotes (some have a meaning in batch files).</summary>
    private const string QuotedCharacters = "\"&|<>^(),;=%!";

    /// <summary>
    /// "/Name=value": true → "/Name", a date without time of day as yyyy-MM-dd; the value in quotes when needed.
    /// </summary>
    public static string Option(string name, object value) => value switch
    {
        true => $"/{name}",
        false => $"/{name}=false",
        DateTime date => $"/{name}={date.ToString(date.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)}",
        string text => $"/{name}={Quote(IsInQuotes(text) ? $"\"{text}\"" : text)}",
        _ => $"/{name}={Convert.ToString(value, CultureInfo.InvariantCulture)}",
    };

    /// <summary>The parser takes outer quotes off a value, so a value that has its own needs one more pair.</summary>
    private static bool IsInQuotes(string text) => text.Length >= 2 && text[0] == '"' && text[^1] == '"';

    /// <summary>The text as one word: in quotes when needed, quotes inside as \", backslashes before a quote doubled.</summary>
    public static string Quote(string text)
    {
        if (!text.Any(character => char.IsWhiteSpace(character) || QuotedCharacters.Contains(character)))
        {
            return text;
        }
        StringBuilder quoted = new("\"");
        int backslashes = 0;
        foreach (char character in text)
        {
            if (character == '"')
            {
                quoted.Append('\\', backslashes + 1);
            }
            backslashes = character == '\\' ? backslashes + 1 : 0;
            quoted.Append(character);
        }
        return quoted.Append('\\', backslashes).Append('"').ToString();
    }

    /// <summary>
    /// A word (from <see cref="Option"/> or <see cref="Quote"/>) for a batch file: % doubled. The Windows command processor
    /// doesn't know \": a word with a quote inside gets ^ before each special character, also before its quotes.
    /// </summary>
    public static string ForBatchFile(string word)
    {
        string text = word.Replace("%", "%%");
        return text.Count(character => character == '"') <= 2
            ? text
            : string.Concat(text.Select(character => "\"&|<>^()".Contains(character) ? $"^{character}" : character.ToString()));
    }
}
