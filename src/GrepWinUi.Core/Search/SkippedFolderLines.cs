using System.Text.RegularExpressions;

namespace GrepWinUi.Core.Search;

/// <summary>
/// "Skip folders" as lines, one folder name per line ↔ names separated by blanks (wildcards allowed), or one
/// regular expression with "|".
/// </summary>
/// <param name="Lines">Folder names, e.g. <c>bin</c> or <c>obj*</c>, or regular expressions.</param>
/// <param name="AreRegex">True when the lines are regular expressions.</param>
public sealed record SkippedFolderLines(IReadOnlyList<string> Lines, bool AreRegex = false) : ILineList
{
    /// <summary>Names of folders that are often skipped (build output, version control, packages).</summary>
    public static IReadOnlyList<string> CommonNames { get; } = [".git", ".vs", ".svn", "bin", "obj", "node_modules", "packages"];

    /// <summary>Line for a common name: the name, or a regular expression for exactly this name (<c>^\.git$</c>).</summary>
    public static string LineOf(string name, bool regularExpression) => regularExpression ? $"^{Regex.Escape(name)}$" : name;

    /// <summary>
    /// One input text; blank lines and duplicates (case ignored) are left out. Only the last name of a path is
    /// used (the filter compares names); a blank in a name becomes "?" (any one character). Regular expressions stay as they are.
    /// </summary>
    public (string Text, bool IsRegex) Combine() => AreRegex
        ? (string.Join('|', Lines.Where(line => !string.IsNullOrWhiteSpace(line)).Distinct(StringComparer.Ordinal)), true)
        : (string.Join(' ', Lines.Select(Name).Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)), false);

    /// <summary>Splits the "Skip folders" input into lines.</summary>
    public static SkippedFolderLines Split(string text, bool regularExpression = false) =>
        new(string.IsNullOrWhiteSpace(text) ? []
            : regularExpression ? SearchStringLines.SplitRegex(text)
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), regularExpression);

    /// <inheritdoc/>
    public string? Problem() => AreRegex ? SearchStringLines.RegexProblem(Lines) : null;

    private static string Name(string line)
    {
        string path = line.Trim().Trim('"').TrimEnd('\\', '/', ' ');
        string name = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        return string.Join('?', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
