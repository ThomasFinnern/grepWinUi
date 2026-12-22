namespace GrepWinUi.Core.Search;

/// <summary>Kinds of names in Tools → Copy file/folder names to clipboard.</summary>
public enum FileNameKind
{
    /// <summary>Name with extension, e.g. "a.cs".</summary>
    Name,

    /// <summary>Name without extension, e.g. "a".</summary>
    NameWithoutExtension,

    /// <summary>Complete path, e.g. "d:\src\a.cs".</summary>
    FullPath,

    /// <summary>Folder of the file, e.g. "d:\src".</summary>
    Folder,
}

/// <summary>Names of the found files as a list for the clipboard.</summary>
public static class FileNameList
{
    /// <summary>
    /// The names in the order of the files. Without <paramref name="withDuplicates"/> each name comes once (whole names
    /// compared, case ignored).
    /// </summary>
    public static IReadOnlyList<string> Create(IEnumerable<string> paths, FileNameKind kind, bool withDuplicates)
    {
        IEnumerable<string> names = paths.Select(path => NameOf(path, kind));
        return [.. withDuplicates ? names : names.Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static string NameOf(string path, FileNameKind kind) => kind switch
    {
        FileNameKind.Name => Path.GetFileName(path),
        FileNameKind.NameWithoutExtension => Path.GetFileNameWithoutExtension(path),
        FileNameKind.Folder => Path.GetDirectoryName(path) ?? path,
        _ => path,
    };
}
