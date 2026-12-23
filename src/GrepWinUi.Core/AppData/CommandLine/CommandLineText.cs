using System.Reflection;
using CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.AppData.CommandLine;

/// <summary>
/// The command line of a search (Tools → Copy search as command line). Options have the names of the query and view fields,
/// so a new option is written too without a change here.
/// </summary>
public static class CommandLineText
{
    /// <summary>Options without effect while the option they belong to is off.</summary>
    private static readonly Dictionary<string, string> BelongsTo = new()
    {
        [nameof(SearchQuery.Columns)] = nameof(SearchQuery.OnlyInColumns),
        [nameof(SearchQuery.Fields)] = nameof(SearchQuery.OnlyInFields),
        [nameof(SearchQuery.FieldSeparator)] = nameof(SearchQuery.OnlyInFields),
        [nameof(SearchQuery.ModifiedWithinLast)] = nameof(SearchQuery.FilterByFileDate),
        [nameof(SearchQuery.ModifiedWithinValue)] = nameof(SearchQuery.ModifiedWithinLast),
        [nameof(SearchQuery.ModifiedWithinUnit)] = nameof(SearchQuery.ModifiedWithinLast),
        [nameof(SearchQuery.ModifiedBetween)] = nameof(SearchQuery.FilterByFileDate),
        [nameof(SearchQuery.ModifiedFrom)] = nameof(SearchQuery.ModifiedBetween),
        [nameof(SearchQuery.ModifiedTo)] = nameof(SearchQuery.ModifiedBetween),
        [nameof(SearchQuery.SkippedExtensions)] = nameof(SearchQuery.SkipByExtension),
        [nameof(SearchQuery.LimitFolderDepth)] = nameof(SearchQuery.IncludeSubfolders),
        [nameof(SearchQuery.MaxFolderDepth)] = nameof(SearchQuery.LimitFolderDepth),
        [nameof(SearchQuery.FolderNamePattern)] = nameof(SearchQuery.FolderNamesAsRegex),
        [nameof(SearchQuery.RegularExpressionOn)] = nameof(SearchQuery.FolderNamesAsRegex),
        [nameof(SearchQuery.BaseNamePattern)] = nameof(SearchQuery.BaseNameAsRegex),
        [nameof(SearchQuery.SkippedFolders)] = nameof(SearchQuery.SkipFolders),
        [nameof(SearchQuery.SkipFoldersAsRegex)] = nameof(SearchQuery.SkipFolders),
        [nameof(SearchQuery.BackupFolder)] = nameof(SearchQuery.UseBackupFolder),
    };

    /// <summary>Words of the command line: the options that differ from <paramref name="start"/>, then "Search".</summary>
    /// <param name="query">Search of the window.</param>
    /// <param name="view">View options of the window.</param>
    /// <param name="start">Values a command line starts with.</param>
    public static IReadOnlyList<string> Words(SearchQuery query, ResultViewOptions view, CommandLineTarget start)
    {
        List<string> words = [];
        foreach (string name in CommandLineParser.OptionNames<AppCommandLine>().Where(name => !CommandLineMapping.ProgramOptions.Contains(name)))
        {
            PropertyInfo? field = typeof(SearchQuery).GetProperty(name);
            (object? value, object? standard) = field is not null
                ? (field.GetValue(query), field.GetValue(start.Query))
                : (typeof(ResultViewOptions).GetProperty(name)!.GetValue(view), typeof(ResultViewOptions).GetProperty(name)!.GetValue(start.View));
            if (value is not null && !value.Equals(standard) && HasEffect(name, query))
            {
                words.Add(CommandLineWriter.Option(name, value));
            }
        }
        return [.. words, AppCommandLine.SearchCommand];
    }

    /// <summary>Line for a batch file; <paramref name="program"/> is the path of the program file.</summary>
    public static string ForBatchFile(IEnumerable<string> words, string program) =>
        string.Join(' ', words.Prepend($"\"{program}\"").Select(CommandLineWriter.ForBatchFile));

    /// <summary>Line for a command file (CmdFile=file).</summary>
    public static string ForCommandFile(IEnumerable<string> words) => string.Join(' ', words);

    /// <summary>What to know about the line, for the window; empty when there is nothing.</summary>
    public static string Notes(SearchQuery query, string line, bool batchFile) => string.Join(Environment.NewLine, new[]
    {
        query.OnlyInFilesOfCurrentResult
            ? "\"Only in files of current result\" is left out: a command line searches the folder." : "",
        batchFile && line.Any(character => character > 127)
            ? "The line has letters like umlauts: save the batch file as UTF-8 and put \"chcp 65001 >nul\" in the line before." : "",
        batchFile ? "" : "In a command file, options of earlier lines still count. The line fits as the first search of the file.",
    }.Where(note => note.Length > 0));

    private static bool HasEffect(string name, SearchQuery query) =>
        !BelongsTo.TryGetValue(name, out string? owner)
        || ((bool)typeof(SearchQuery).GetProperty(owner)!.GetValue(query)! && HasEffect(owner, query));
}
