namespace GrepWinUi.Core.Help;

/// <summary>Ids of the README headings that F1 in a dialog opens. A test checks that each heading exists.</summary>
public static class HelpSections
{
    /// <summary>Search properties dialog.</summary>
    public const string Searching = "searching";

    /// <summary>Lines editor of the search string.</summary>
    public const string SearchString = "search-string";

    /// <summary>Folder window, lines editor of file names, skipped folders and extensions.</summary>
    public const string FilesAndFolders = "files-and-folders";

    /// <summary>Replace properties dialog.</summary>
    public const string Replace = "replace";

    /// <summary>Settings dialog.</summary>
    public const string Settings = "settings-and-styles";

    /// <summary>All ids.</summary>
    public static IReadOnlyList<string> All { get; } = [Searching, SearchString, FilesAndFolders, Replace, Settings];
}
