namespace GrepWinUi.Core.Search;

/// <summary>"Skip by extension" as lines, one extension per line ↔ extensions separated by blanks.</summary>
/// <param name="Lines">Extensions, e.g. <c>*.exe</c>, <c>.exe</c> or <c>exe</c>.</param>
public sealed record SkippedExtensionLines(IReadOnlyList<string> Lines) : ILineList
{
    /// <summary>Extensions of files that are often skipped (programs, archives, pictures, documents, media).</summary>
    public static IReadOnlyList<string> CommonExtensions { get; } =
    [
        "*.exe", "*.dll", "*.pdb", "*.obj", "*.zip", "*.7z", "*.gz", "*.jar", "*.png", "*.jpg", "*.gif", "*.ico",
        "*.pdf", "*.mp3", "*.mp4", "*.log", "*.min.js", "*.map",
    ];

    /// <summary>Always false: "Skip by extension" has no regular expressions.</summary>
    public bool AreRegex => false;

    /// <summary>
    /// One input text with all extensions written as "*.exe" (<see cref="FileFilter.ExtensionPatterns"/>), each once
    /// (case ignored); a line may hold several.
    /// </summary>
    public (string Text, bool IsRegex) Combine() => (string.Join(' ', FileFilter.ExtensionPatterns(string.Join(' ', Lines))
        .Distinct(StringComparer.OrdinalIgnoreCase)), false);

    /// <summary>Splits the "Skip by extension" input into lines, written as "*.exe".</summary>
    public static SkippedExtensionLines Split(string text) => new(FileFilter.ExtensionPatterns(text));

    /// <inheritdoc/>
    public string? Problem() => null;
}
