using System.IO.Compression;
using System.IO.Enumeration;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Finds the files to search: the folders of "Folder name" (<see cref="FolderList"/>, each with its
/// subfolders if wanted, all or up to a depth), filtered by <see cref="FileFilter"/> (file names as wildcards like "*.cs *.md"
/// with Windows rules or as RegEx, skip by extension, skip folders, folder names / base name as RegEx).
/// Each file comes once, files of a folder before its subfolders, both sorted by name. Missing folders
/// and folders that can't be read are skipped and noted in <see cref="Problems"/>.
/// With "Search inside ZIP archives" a ZIP file is treated like a folder (<see cref="ZipFiles"/>): the filters apply
/// to the files inside, all its folders are searched; a ZIP file inside a ZIP file is left out.
/// </summary>
public sealed class FileFinder
{
    /// <summary>A found file; the time of the last change only for a file inside a ZIP file.</summary>
    private readonly record struct Found(string Path, DateTime? ModifiedInZip = null);

    private readonly List<string> _problems = [];

    /// <summary>Folders looked into so far.</summary>
    public int FoldersSearched { get; private set; }

    /// <summary>Texts about folders that were missing or could not be read.</summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>Splits the file names text into patterns; empty text means all files.</summary>
    public static IReadOnlyList<string> Patterns(string fileNames)
    {
        string[] patterns = fileNames.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return patterns.Length > 0 ? patterns : ["*"];
    }

    /// <summary>True when <paramref name="fileName"/> (name only) matches one of the patterns.</summary>
    public static bool Matches(string fileName, IReadOnlyList<string> patterns) =>
        patterns.Any(pattern => FileSystemName.MatchesWin32Expression(
            FileSystemName.TranslateWin32Expression(pattern), fileName, ignoreCase: true));

    /// <summary>Files in <paramref name="folder"/> matching <paramref name="fileNames"/> (no other filters).</summary>
    public IEnumerable<string> Find(string folder, string fileNames, bool includeSubfolders, CancellationToken cancel) =>
        Find(new SearchQuery { FolderName = folder, FileNames = fileNames, IncludeSubfolders = includeSubfolders }, cancel);

    /// <summary>Files of the folders and filters of <paramref name="query"/>.</summary>
    /// <param name="query">Folders and filters.</param>
    /// <param name="cancel">Stops finding.</param>
    /// <param name="now">Start of the search for "Modified within last"; null = now.</param>
    /// <exception cref="ArgumentException">A RegEx of the filters is not valid (thrown at once, not while iterating).</exception>
    public IEnumerable<string> Find(SearchQuery query, CancellationToken cancel, DateTime? now = null)
    {
        FileFilter filter = FileFilter.Create(query);
        FileDateFilter dates = FileDateFilter.Create(query, now ?? DateTime.Now);
        IReadOnlyList<string> folders = FolderList.Split(query.FolderName);
        if (folders.Count == 0)
        {
            _problems.Add("No folder given.");
            return [];
        }

        List<string> roots = [];
        foreach (string folder in folders)
        {
            if (Directory.Exists(folder))
            {
                roots.Add(folder);
            }
            else
            {
                _problems.Add($"Folder not found: '{folder}'");
            }
        }
        return FindInAll(roots, filter, dates, SubfolderLevels(query), query.SearchInsideZipArchives, cancel);
    }

    /// <summary>Levels of subfolders to search below each start folder: 0 = none, <see cref="int.MaxValue"/> = all.</summary>
    private static int SubfolderLevels(SearchQuery query) =>
        !query.IncludeSubfolders ? 0 : query.LimitFolderDepth ? Math.Max(0, query.MaxFolderDepth) : int.MaxValue;

    /// <summary>Files of all start folders; a file found from two overlapping start folders comes once.</summary>
    private IEnumerable<string> FindInAll(
        List<string> roots, FileFilter filter, FileDateFilter dates, int subfolderLevels, bool insideZips, CancellationToken cancel)
    {
        HashSet<string> found = new(StringComparer.OrdinalIgnoreCase);
        // Upper and lower case differ inside a ZIP file.
        HashSet<string> foundInZips = new(StringComparer.Ordinal);
        foreach (string root in roots)
        {
            string fullRoot = Path.GetFullPath(root);
            foreach (Found file in FindIn(fullRoot, fullRoot, filter, subfolderLevels, insideZips, cancel))
            {
                if (dates.IsActive && !dates.Accepts(file.ModifiedInZip ?? LastWriteTime(file.Path)))
                {
                    continue;
                }
                if ((file.ModifiedInZip is null ? found : foundInZips).Add(file.Path))
                {
                    yield return file.Path;
                }
            }
        }
    }

    private IEnumerable<Found> FindIn(
        string root, string folder, FileFilter filter, int subfolderLevels, bool insideZips, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested)
        {
            yield break;
        }

        FoldersSearched++;
        bool searchesFiles = filter.SearchesFilesIn(folder);
        if (searchesFiles || insideZips)
        {
            string relative = Path.GetRelativePath(root, folder);
            relative = relative == "." ? "" : relative;
            foreach (string file in Read(folder, Directory.EnumerateFiles))
            {
                if (cancel.IsCancellationRequested)
                {
                    yield break;
                }
                string name = Path.GetFileName(file);
                if (insideZips && ZipFiles.IsArchiveName(name))
                {
                    foreach (Found inside in filter.SkipsExtension(name) ? [] : FindInZip(file, Path.Join(relative, name), filter))
                    {
                        yield return inside;
                    }
                }
                else if (searchesFiles && filter.Accepts(relative, name))
                {
                    yield return new Found(file);
                }
            }
        }

        if (subfolderLevels == 0)
        {
            yield break;
        }
        foreach (string subfolder in Read(folder, Directory.EnumerateDirectories))
        {
            if (filter.SkipsFolder(Path.GetRelativePath(root, subfolder)))
            {
                continue;
            }
            foreach (Found file in FindIn(root, subfolder, filter, subfolderLevels - 1, insideZips, cancel))
            {
                yield return file;
            }
        }
    }

    /// <summary>
    /// Files of a ZIP file that pass the filters, sorted by path. A damaged archive and files with a password
    /// are noted in <see cref="Problems"/>, once per archive.
    /// </summary>
    /// <param name="archive">Full path of the ZIP file.</param>
    /// <param name="relative">Its path below the start folder.</param>
    /// <param name="filter">Filters for the files inside.</param>
    private List<Found> FindInZip(string archive, string relative, FileFilter filter)
    {
        List<Found> files = [];
        int encrypted = 0;
        try
        {
            using ZipArchive zip = ZipFiles.Open(archive);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (ZipFiles.InsidePath(entry) is not string inside || ZipFiles.IsArchiveName(inside))
                {
                    continue;
                }
                string[] parts = inside.Split('\\');
                string[] folders = parts[..^1];
                string folder = string.Join('\\', [relative, .. folders]);
                bool skipped = Enumerable.Range(1, folders.Length)
                    .Any(count => filter.SkipsFolder(string.Join('\\', [relative, .. folders[..count]])));
                if (skipped || !filter.SearchesFilesIn(folder) || !filter.Accepts(folder, parts[^1]))
                {
                    continue;
                }
                if (entry.IsEncrypted)
                {
                    encrypted++;
                    continue;
                }
                files.Add(new Found($"{archive}\\{inside}", entry.LastWriteTime.DateTime));
            }
        }
        catch (Exception ex) when (ZipFiles.IsReadError(ex))
        {
            _problems.Add($"ZIP file not readable: '{archive}' ({ex.Message})");
        }
        if (encrypted > 0)
        {
            _problems.Add($"ZIP file with password, {encrypted} files not searched: '{archive}'");
        }
        files.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Path, b.Path));
        return files;
    }

    /// <summary>Last modified time of a file (local time); a file that can't be read gives <see cref="DateTime.MinValue"/>.</summary>
    private static DateTime LastWriteTime(string file)
    {
        try
        {
            return File.GetLastWriteTime(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return DateTime.MinValue;
        }
    }

    /// <summary>Entries of a folder sorted by name; a folder that can't be read gives none (problem noted).</summary>
    private List<string> Read(string folder, Func<string, IEnumerable<string>> entries)
    {
        try
        {
            List<string> result = [.. entries(folder)];
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            _problems.Add($"Folder not readable: '{folder}' ({ex.Message})");
            return [];
        }
    }
}
