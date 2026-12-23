namespace GrepWinUi.Core.AppData.Search;

/// <summary>Texts and checks the search form and result form need about a <see cref="SearchQuery"/>.</summary>
public static class SearchQueryText
{
    /// <summary>Folder names longer than this are shortened in the title.</summary>
    public const int MaxTitleFolderLength = 32;

    /// <summary>
    /// Short title as in the old program: "search string :: file names :: folder".
    /// A long folder is shortened to "..." + its last 30 characters.
    /// </summary>
    public static string Title(SearchQuery query)
    {
        string folder = query.FolderName.Length > MaxTitleFolderLength
            ? "..." + query.FolderName[^(MaxTitleFolderLength - 2)..]
            : query.FolderName;
        return $"{query.SearchString} :: {query.FileNames} :: {folder}";
    }

    /// <summary>
    /// The whole search as one readable line (Tools → Copy search description): "foo :: *.cs :: d:\src :: Match case, Skip
    /// folders (bin obj)". Full folder, then the options that differ from the standard, named as in the dialog.
    /// </summary>
    public static string Description(SearchQuery query)
    {
        string options = string.Join(", ", Options(query));
        return $"{query.SearchString} :: {query.FileNames} :: {query.FolderName}" + (options.Length > 0 ? " :: " + options : "");
    }

    private static IEnumerable<string> Options(SearchQuery q) => new[]
    {
        (q.WholeWordsOnly, "Whole words only"),
        (q.MatchCase, "Match case"),
        (q.RegularExpression, "Regular expression"),
        (q.FirstMatchPerFileOnly, "First match per file only"),
        (q.ListFilesWithoutMatch, "List files without match"),
        (q.NonMatchingLines, "Non matching lines"),
        (q.OnlyInFilesOfCurrentResult, "Only in files of current result"),
        (q.MatchWholeLine, "Match whole line"),
        (q.FileNamesOnly, "File names only"),
        (q.OnlyInColumns, $"Only in columns ({q.Columns})"),
        (q.OnlyInFields, $"Only in fields ({q.Fields}, separator {q.FieldSeparator})"),
        (q.FilterByFileDate && q.ModifiedWithinLast, $"Modified within last {q.ModifiedWithinValue} {q.ModifiedWithinUnit}"),
        (q.FilterByFileDate && q.ModifiedBetween, $"Modified between {q.ModifiedFrom:yyyy-MM-dd} and {q.ModifiedTo:yyyy-MM-dd}"),
        (q.FileNamesAsRegex, "File names as RegEx"),
        (q.SearchInsideZipArchives, "Search inside ZIP archives"),
        (q.SkipBinaryFiles, "Skip binary files"),
        (q.OnlyBinaryFiles, "Only binary files"),
        (q.SkipByExtension, $"Skip by extension ({q.SkippedExtensions})"),
        (!q.IncludeSubfolders, "Without subfolders"),
        (q.IncludeSubfolders && q.LimitFolderDepth, $"Limit depth to {q.MaxFolderDepth} levels"),
        (q.FolderNamesAsRegex, $"Folder names as RegEx ({q.FolderNamePattern})"),
        (q.BaseNameAsRegex, $"Base name as RegEx ({q.BaseNamePattern})"),
        (q.SkipFolders, $"Skip folders{(q.SkipFoldersAsRegex ? " as RegEx" : "")} ({q.SkippedFolders})"),
    }.Where(option => option.Item1).Select(option => option.Item2);

    /// <summary>
    /// Dropdown items: the current value first (if not empty), then the list items without it.
    /// </summary>
    public static IReadOnlyList<string> DropDownItems(string current, IEnumerable<string> items, StringComparer comparer)
    {
        List<string> result = current.Length > 0 ? [current] : [];
        foreach (string item in items)
        {
            if (!result.Contains(item, comparer))
            {
                result.Add(item);
            }
        }
        return result;
    }

    /// <summary>True when an option of the file names section differs from its default (its "[+]" starts open).</summary>
    public static bool HasFileNameOptions(SearchQuery query)
    {
        SearchQuery d = new();
        return query.FileNamesAsRegex != d.FileNamesAsRegex
            || query.SearchInsideZipArchives != d.SearchInsideZipArchives
            || query.SkipBinaryFiles != d.SkipBinaryFiles
            || query.OnlyBinaryFiles != d.OnlyBinaryFiles
            || query.SkipByExtension != d.SkipByExtension;
    }

    /// <summary>True when an option of the folder section differs from its default (its "[+]" starts open).</summary>
    public static bool HasFolderOptions(SearchQuery query)
    {
        SearchQuery d = new();
        return query.IncludeSubfolders != d.IncludeSubfolders
            || query.LimitFolderDepth != d.LimitFolderDepth
            || query.FolderNamesAsRegex != d.FolderNamesAsRegex
            || query.FolderNamePattern != d.FolderNamePattern
            || query.BaseNameAsRegex != d.BaseNameAsRegex
            || query.SkipFolders != d.SkipFolders;
    }
}
