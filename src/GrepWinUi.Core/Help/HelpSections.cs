namespace GrepWinUi.Core.Help;

/// <summary>Ids of the README headings that F1 in a dialog or in the file view opens. A test checks that each heading exists.</summary>
public static class HelpSections
{
    /// <summary>Search properties dialog.</summary>
    public const string Searching = "searching";

    /// <summary>Lines editor of the search string.</summary>
    public const string SearchString = "search-string";

    /// <summary>Folder window, lines editor of file names, skipped folders and extensions.</summary>
    public const string FilesAndFolders = "files-and-folders";

    /// <summary>File view.</summary>
    public const string Results = "results";

    /// <summary>Replace properties dialog.</summary>
    public const string Replace = "replace";

    /// <summary>Settings dialog.</summary>
    public const string Settings = "settings-and-styles";

    /// <summary>Window "Copy search as command line".</summary>
    public const string CommandLine = "command-line";

    /// <summary>All ids.</summary>
    public static IReadOnlyList<string> All { get; } = [Searching, SearchString, FilesAndFolders, Results, Replace, Settings, CommandLine];
}
