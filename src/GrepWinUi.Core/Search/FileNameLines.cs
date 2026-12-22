namespace GrepWinUi.Core.Search;

/// <summary>
/// File names of a search, one pattern per line ↔ the "File names" input (patterns separated by blanks, or one
/// regular expression with "|").
/// </summary>
/// <param name="Lines">Wildcard patterns (<c>*.cs</c>) or regular expressions.</param>
/// <param name="AreRegex">True when the lines are regular expressions ("File names as RegEx").</param>
public sealed record FileNameLines(IReadOnlyList<string> Lines, bool AreRegex) : ILineList
{
    /// <summary>
    /// One input text for all lines; blank lines and duplicates (case ignored) are left out. Wildcards:
    /// ".cs" becomes "*.cs"; a line only made of words that start with "*" or "." holds several patterns; in any
    /// other line a blank belongs to the file name and becomes "?" (any one character).
    /// </summary>
    public (string Text, bool IsRegex) Combine() => AreRegex
        ? (string.Join('|', Lines.Where(line => !string.IsNullOrWhiteSpace(line)).Distinct(StringComparer.Ordinal)), true)
        : (string.Join(' ', Lines.SelectMany(Patterns).Distinct(StringComparer.OrdinalIgnoreCase)), false);

    /// <summary>Splits the "File names" input into lines.</summary>
    public static FileNameLines Split(string fileNames, bool regularExpression) =>
        new(string.IsNullOrWhiteSpace(fileNames) ? []
            : regularExpression ? SearchStringLines.SplitRegex(fileNames)
            : Words(fileNames), regularExpression);

    /// <inheritdoc/>
    public string? Problem() => AreRegex ? SearchStringLines.RegexProblem(Lines) : null;

    private static IEnumerable<string> Patterns(string line)
    {
        string[] words = Words(line);
        return words.Length > 1 && !words.All(word => word[0] is '*' or '.')
            ? [string.Join('?', words)]
            : words.Select(word => word[0] == '.' ? "*" + word : word);
    }

    private static string[] Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
