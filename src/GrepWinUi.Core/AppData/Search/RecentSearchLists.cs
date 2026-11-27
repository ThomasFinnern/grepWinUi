using RecentLists;
using SaveAndLoad;

namespace GrepWinUi.Core.AppData.Search;

/// <summary>
/// Search string tokens: last used search strings plus fixed ones (dropdown of the search string).
/// Case matters. Limits come from <see cref="Config.AppConfig.SearchStringTokens"/>.
/// </summary>
public sealed class SearchStringList : PinnedRecentList<string>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "SearchStrings.json";

    /// <summary>Empty list, up to 30 used and 15 fixed items until the settings are applied.</summary>
    public SearchStringList() : base(maxCount: 30, maxFixedCount: 15, comparer: StringComparer.Ordinal) { }
}

/// <summary>
/// File name tokens: last used file name patterns plus fixed ones (dropdown of the file names).
/// Case is ignored, as in Windows. Limits come from <see cref="Config.AppConfig.FileNameTokens"/>.
/// </summary>
public sealed class FileNamesList : PinnedRecentList<string>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "FileNames.json";

    /// <summary>Empty list, up to 30 used and 15 fixed items until the settings are applied.</summary>
    public FileNamesList() : base(maxCount: 30, maxFixedCount: 15, comparer: StringComparer.OrdinalIgnoreCase) { }
}

/// <summary>
/// Folder name tokens: last used folder names plus fixed ones (dropdown of the folder name).
/// Case is ignored, as in Windows. Limits come from <see cref="Config.AppConfig.FolderNameTokens"/>.
/// </summary>
public sealed class FolderNameList : PinnedRecentList<string>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "FolderNames.json";

    /// <summary>Empty list, up to 40 used and 15 fixed items until the settings are applied.</summary>
    public FolderNameList() : base(maxCount: 40, maxFixedCount: 15, comparer: StringComparer.OrdinalIgnoreCase) { }
}

/// <summary>Last used replace strings (dropdown of the replace dialog). Case matters.</summary>
public sealed class ReplaceStringList : RecentList<string>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "ReplaceStrings.json";

    /// <summary>Empty list, up to 30 items.</summary>
    public ReplaceStringList() : base(maxCount: 30, comparer: StringComparer.Ordinal) { }
}

/// <summary>Last used backup folders (dropdown of the replace dialog). Case is ignored, as in Windows.</summary>
public sealed class BackupFolderList : RecentList<string>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "BackupFolders.json";

    /// <summary>Empty list, up to 15 items.</summary>
    public BackupFolderList() : base(comparer: StringComparer.OrdinalIgnoreCase) { }
}

/// <summary>Last used complete search queries (File → Last used search queries).</summary>
public sealed class SearchQueryList : RecentList<SearchQuery>, IStorable
{
    /// <inheritdoc/>
    public static string FileName => "SearchQueries.json";

    /// <summary>Empty list, up to 15 items; equal queries (all values) count as one.</summary>
    public SearchQueryList() : base(comparer: SearchQueryComparer.Instance) { }
}
