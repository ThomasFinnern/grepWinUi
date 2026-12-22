namespace GrepWinUi.Core.Search;

/// <summary>"Skip folders" as lines, one folder name per line ↔ names separated by blanks (wildcards allowed).</summary>
/// <param name="Lines">Folder names, e.g. <c>bin</c> or <c>obj*</c>.</param>
public sealed record SkippedFolderLines(IReadOnlyList<string> Lines) : ILineList
{
    /// <summary>Names of folders that are often skipped (build output, version control, packages).</summary>
    public static IReadOnlyList<string> CommonNames { get; } = [".git", ".vs", ".svn", "bin", "obj", "node_modules", "packages"];

    /// <summary>Always false: "Skip folders" has no regular expressions.</summary>
    public bool AreRegex => false;

    /// <summary>
    /// One input text; blank lines and duplicates (case ignored) are left out. Only the last name of a path is
    /// used (the filter compares names); a blank in a name becomes "?" (any one character).
    /// </summary>
    public (string Text, bool IsRegex) Combine() => (string.Join(' ', Lines.Select(Name)
        .Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)), false);

    /// <summary>Splits the "Skip folders" input into lines.</summary>
    public static SkippedFolderLines Split(string text) =>
        new(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <inheritdoc/>
    public string? Problem() => null;

    private static string Name(string line)
    {
        string path = line.Trim().Trim('"').TrimEnd('\\', '/', ' ');
        string name = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        return string.Join('?', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
