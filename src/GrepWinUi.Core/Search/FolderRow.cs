namespace GrepWinUi.Core.Search;

/// <summary>A row of the folder window ("..." button of "Folder name"): a folder and whether it is searched.</summary>
/// <param name="Path">Folder path as typed.</param>
/// <param name="IsSearched">True when the folder belongs to the search (ticked).</param>
public sealed record FolderRow(string Path, bool IsSearched)
{
    /// <summary>Number of rows filled with last used folders (more only when more folders are searched).</summary>
    public const int FilledRows = 10;

    /// <summary>
    /// Rows for a "Folder name" text: its folders (ticked), then the last used ones (not ticked) up to
    /// <see cref="FilledRows"/>, each folder once (case and a "\" at the end ignored).
    /// </summary>
    /// <param name="folderNames">Current "Folder name" text.</param>
    /// <param name="recentTexts">Last used "Folder name" texts, newest first; each may hold several folders.</param>
    /// <param name="folderExists">Folder check for <see cref="FolderList.Split"/>; null = the file system.</param>
    public static IReadOnlyList<FolderRow> Create(
        string folderNames, IEnumerable<string> recentTexts, Func<string, bool>? folderExists = null)
    {
        List<FolderRow> rows = [.. FolderList.Split(folderNames, folderExists).DistinctBy(Key).Select(folder => new FolderRow(folder, true))];
        HashSet<string> known = [.. rows.Select(row => Key(row.Path))];
        foreach (string text in recentTexts)
        {
            if (rows.Count >= FilledRows)
            {
                break;
            }
            foreach (string folder in FolderList.Split(text, folderExists))
            {
                if (rows.Count < FilledRows && known.Add(Key(folder)))
                {
                    rows.Add(new FolderRow(folder, false));
                }
            }
        }
        return rows;
    }

    /// <summary>
    /// "Folder name" text of the ticked rows: separated by blanks, a folder with blanks in double quotes
    /// (without quotes when it is the only one and exists). Blank rows and duplicates are left out.
    /// </summary>
    public static string Combine(IEnumerable<FolderRow> rows, Func<string, bool>? folderExists = null)
    {
        List<string> folders = [.. rows.Where(row => row.IsSearched).Select(row => Clean(row.Path))
            .Where(folder => folder.Length > 0).DistinctBy(Key)];
        return folders.Count == 1 && (folderExists ?? Directory.Exists)(folders[0])
            ? folders[0]
            : string.Join(' ', folders.Select(folder => folder.Any(char.IsWhiteSpace) ? $"\"{folder}\"" : folder));
    }

    /// <summary>Path without quotes and blanks around it (e.g. from "Copy as path" in Explorer).</summary>
    public static string Clean(string path) => path.Replace("\"", "", StringComparison.Ordinal).Trim();

    private static string Key(string path) => Clean(path).TrimEnd('\\', '/').ToUpperInvariant();
}
