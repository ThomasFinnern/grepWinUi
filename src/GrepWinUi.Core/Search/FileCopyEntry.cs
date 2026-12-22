namespace GrepWinUi.Core.Search;

/// <summary>A copy entry of the right click menu of the file list.</summary>
/// <param name="Label">Menu text.</param>
/// <param name="TextOf">Text for the clipboard, made from the full path of the file.</param>
public sealed record FileCopyEntry(string Label, Func<string, string> TextOf)
{
    /// <summary>All copy entries in menu order: file name, path (folder), complete path.</summary>
    public static IReadOnlyList<FileCopyEntry> All { get; } =
    [
        new("Copy file name", path => Path.GetFileName(path)),
        new("Copy path", path => Path.GetDirectoryName(path) ?? path),
        new("Copy complete path", path => path),
    ];
}
