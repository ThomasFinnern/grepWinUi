using CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.AppData.CommandLine;

/// <summary>What the options of a command line set: the query, the view and the program values.</summary>
/// <param name="query">Query built so far (starts with the standard values).</param>
/// <param name="view">View options built so far (starts with a copy of the settings).</param>
public sealed class CommandLineTarget(SearchQuery query, ResultViewOptions view)
{
    /// <summary>Query for the next Search.</summary>
    public SearchQuery Query { get; private set; } = query;

    /// <summary>OpenQuery: the query of a file takes the place of the one built so far; the options of the same line win over it.</summary>
    /// <param name="opened">Query of the file.</param>
    /// <param name="items">Options of the line with OpenQuery.</param>
    public void OpenQuery(SearchQuery opened, AppCommandLine items)
    {
        Query = opened;
        CommandLineMapping.ApplyTo(items, this);
    }

    /// <summary>View options of the next result window.</summary>
    public ResultViewOptions View { get; } = view;

    /// <summary>/CloseAfterCommandsDone: end the program when all commands are done.</summary>
    public bool CloseAtEnd { get; set; }

    /// <summary>/ReopenLastSearches: reopen the windows of the last exit (null = not given).</summary>
    public bool? Reopen { get; set; }
}

/// <summary>
/// Option table of the command line: each option of <see cref="AppCommandLine"/> has one explicit line that says
/// where its value goes (<see cref="CommandLineTarget"/>). A new option = a property in <see cref="AppCommandLine"/>
/// + one line in <see cref="OptionTable"/> (a test checks both lists are equal). Also the start decisions.
/// </summary>
public static class CommandLineMapping
{
    /// <summary>Most nested command files (CmdFile inside CmdFile …).</summary>
    public const int MaxCommandFileDepth = 10;

    /// <summary>Options that steer the program, not the search or the view (they don't count as work to do).</summary>
    public static IReadOnlySet<string> ProgramOptions { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        nameof(AppCommandLine.CloseAfterCommandsDone),
        nameof(AppCommandLine.ReopenLastSearches),
    };

    /// <summary>
    /// Option name → what its value does. A line runs only when its option was given (the value is not null).
    /// </summary>
    public static IReadOnlyDictionary<string, Action<AppCommandLine, CommandLineTarget>> OptionTable { get; } =
        new Dictionary<string, Action<AppCommandLine, CommandLineTarget>>(StringComparer.OrdinalIgnoreCase)
        {
            // --- Search string ---
            [nameof(AppCommandLine.SearchString)] = (items, target) => target.Query.SearchString = items.SearchString!,
            [nameof(AppCommandLine.WholeWordsOnly)] = (items, target) => target.Query.WholeWordsOnly = items.WholeWordsOnly!.Value,
            [nameof(AppCommandLine.MatchCase)] = (items, target) => target.Query.MatchCase = items.MatchCase!.Value,
            [nameof(AppCommandLine.RegularExpression)] = (items, target) => target.Query.RegularExpression = items.RegularExpression!.Value,
            [nameof(AppCommandLine.FirstMatchPerFileOnly)] = (items, target) => target.Query.FirstMatchPerFileOnly = items.FirstMatchPerFileOnly!.Value,
            [nameof(AppCommandLine.ListFilesWithoutMatch)] = (items, target) => target.Query.ListFilesWithoutMatch = items.ListFilesWithoutMatch!.Value,
            [nameof(AppCommandLine.NonMatchingLines)] = (items, target) => target.Query.NonMatchingLines = items.NonMatchingLines!.Value,
            [nameof(AppCommandLine.MatchWholeLine)] = (items, target) => target.Query.MatchWholeLine = items.MatchWholeLine!.Value,
            [nameof(AppCommandLine.FileNamesOnly)] = (items, target) => target.Query.FileNamesOnly = items.FileNamesOnly!.Value,

            [nameof(AppCommandLine.OnlyInColumns)] = (items, target) => target.Query.OnlyInColumns = items.OnlyInColumns!.Value,
            [nameof(AppCommandLine.Columns)] = (items, target) => target.Query.Columns = items.Columns!,
            [nameof(AppCommandLine.OnlyInFields)] = (items, target) => target.Query.OnlyInFields = items.OnlyInFields!.Value,
            [nameof(AppCommandLine.Fields)] = (items, target) => target.Query.Fields = items.Fields!,
            [nameof(AppCommandLine.FieldSeparator)] = (items, target) => target.Query.FieldSeparator = items.FieldSeparator!,

            // --- File date ---
            [nameof(AppCommandLine.FilterByFileDate)] = (items, target) => target.Query.FilterByFileDate = items.FilterByFileDate!.Value,
            [nameof(AppCommandLine.ModifiedWithinLast)] = (items, target) => target.Query.ModifiedWithinLast = items.ModifiedWithinLast!.Value,
            [nameof(AppCommandLine.ModifiedWithinValue)] = (items, target) => target.Query.ModifiedWithinValue = items.ModifiedWithinValue!.Value,
            [nameof(AppCommandLine.ModifiedWithinUnit)] = (items, target) => target.Query.ModifiedWithinUnit = items.ModifiedWithinUnit!.Value,
            [nameof(AppCommandLine.ModifiedBetween)] = (items, target) => target.Query.ModifiedBetween = items.ModifiedBetween!.Value,
            [nameof(AppCommandLine.ModifiedFrom)] = (items, target) => target.Query.ModifiedFrom = items.ModifiedFrom!.Value,
            [nameof(AppCommandLine.ModifiedTo)] = (items, target) => target.Query.ModifiedTo = items.ModifiedTo!.Value,

            // --- File names ---
            [nameof(AppCommandLine.FileNames)] = (items, target) => target.Query.FileNames = items.FileNames!,
            [nameof(AppCommandLine.FileNamesAsRegex)] = (items, target) => target.Query.FileNamesAsRegex = items.FileNamesAsRegex!.Value,
            [nameof(AppCommandLine.SearchInsideZipArchives)] = (items, target) => target.Query.SearchInsideZipArchives = items.SearchInsideZipArchives!.Value,
            [nameof(AppCommandLine.SkipBinaryFiles)] = (items, target) => target.Query.SkipBinaryFiles = items.SkipBinaryFiles!.Value,
            [nameof(AppCommandLine.OnlyBinaryFiles)] = (items, target) => target.Query.OnlyBinaryFiles = items.OnlyBinaryFiles!.Value,
            [nameof(AppCommandLine.SkipByExtension)] = (items, target) => target.Query.SkipByExtension = items.SkipByExtension!.Value,
            [nameof(AppCommandLine.SkippedExtensions)] = (items, target) => target.Query.SkippedExtensions = items.SkippedExtensions!,

            // --- Folders ---
            [nameof(AppCommandLine.FolderName)] = (items, target) => target.Query.FolderName = items.FolderName!,
            [nameof(AppCommandLine.IncludeSubfolders)] = (items, target) => target.Query.IncludeSubfolders = items.IncludeSubfolders!.Value,
            [nameof(AppCommandLine.LimitFolderDepth)] = (items, target) => target.Query.LimitFolderDepth = items.LimitFolderDepth!.Value,
            [nameof(AppCommandLine.MaxFolderDepth)] = (items, target) => target.Query.MaxFolderDepth = items.MaxFolderDepth!.Value,
            [nameof(AppCommandLine.FolderNamesAsRegex)] = (items, target) => target.Query.FolderNamesAsRegex = items.FolderNamesAsRegex!.Value,
            [nameof(AppCommandLine.FolderNamePattern)] = (items, target) => target.Query.FolderNamePattern = items.FolderNamePattern!,
            [nameof(AppCommandLine.RegularExpressionOn)] = (items, target) => target.Query.RegularExpressionOn = items.RegularExpressionOn!.Value,
            [nameof(AppCommandLine.BaseNameAsRegex)] = (items, target) => target.Query.BaseNameAsRegex = items.BaseNameAsRegex!.Value,
            [nameof(AppCommandLine.BaseNamePattern)] = (items, target) => target.Query.BaseNamePattern = items.BaseNamePattern!,
            [nameof(AppCommandLine.SkipFolders)] = (items, target) => target.Query.SkipFolders = items.SkipFolders!.Value,
            [nameof(AppCommandLine.SkippedFolders)] = (items, target) => target.Query.SkippedFolders = items.SkippedFolders!,
            [nameof(AppCommandLine.SkipFoldersAsRegex)] = (items, target) => target.Query.SkipFoldersAsRegex = items.SkipFoldersAsRegex!.Value,
            [nameof(AppCommandLine.CountFilesFirst)] = (items, target) => target.Query.CountFilesFirst = items.CountFilesFirst!.Value,

            // --- Replace ---
            [nameof(AppCommandLine.ReplaceString)] = (items, target) => target.Query.ReplaceString = items.ReplaceString!,
            [nameof(AppCommandLine.ConfirmEachFile)] = (items, target) => target.Query.ConfirmEachFile = items.ConfirmEachFile!.Value,
            [nameof(AppCommandLine.CreateBackup)] = (items, target) => target.Query.CreateBackup = items.CreateBackup!.Value,
            [nameof(AppCommandLine.ReplaceOriginalFile)] = (items, target) => target.Query.ReplaceOriginalFile = items.ReplaceOriginalFile!.Value,
            [nameof(AppCommandLine.UseBackupFolder)] = (items, target) => target.Query.UseBackupFolder = items.UseBackupFolder!.Value,
            [nameof(AppCommandLine.BackupFolder)] = (items, target) => target.Query.BackupFolder = items.BackupFolder!,

            // --- View ---
            [nameof(AppCommandLine.KeepLinesBefore)] = (items, target) => target.View.KeepLinesBefore = items.KeepLinesBefore!.Value,
            [nameof(AppCommandLine.KeepLinesAfter)] = (items, target) => target.View.KeepLinesAfter = items.KeepLinesAfter!.Value,
            [nameof(AppCommandLine.ShowLinesBefore)] = (items, target) => target.View.ShowLinesBefore = items.ShowLinesBefore!.Value,
            [nameof(AppCommandLine.ShowLinesAfter)] = (items, target) => target.View.ShowLinesAfter = items.ShowLinesAfter!.Value,

            // --- Program ---
            [nameof(AppCommandLine.CloseAfterCommandsDone)] = (items, target) => target.CloseAtEnd = items.CloseAfterCommandsDone!.Value,
            [nameof(AppCommandLine.ReopenLastSearches)] = (items, target) => target.Reopen = items.ReopenLastSearches!.Value,
        };

    /// <summary>
    /// Runs the table line of each option that was given (in table order), then limits the shown lines of the view
    /// to the kept ones.
    /// </summary>
    public static void ApplyTo(AppCommandLine items, CommandLineTarget target)
    {
        foreach ((string name, Action<AppCommandLine, CommandLineTarget> apply) in OptionTable)
        {
            if (CommandLineParser.IsGiven(items, name))
            {
                apply(items, target);
            }
        }
        target.View.LimitShowToKeep();
    }

    /// <summary>
    /// Words that are folders (Explorer entry "Search with grepWinUi", a folder dropped on the program icon) become the option
    /// FolderName, in addition to folders given there; the other words stay files to open.
    /// </summary>
    /// <param name="line">Parsed command line.</param>
    /// <param name="baseFolder">Start of relative names.</param>
    /// <param name="folderExists">Folder check; null = <see cref="Directory.Exists(string)"/>.</param>
    public static CommandLineResult<AppCommandLine> WithFolderWords(
        CommandLineResult<AppCommandLine> line, string baseFolder, Func<string, bool>? folderExists = null)
    {
        folderExists ??= Directory.Exists;
        ILookup<bool, string> words = line.Files.ToLookup(word => folderExists(FullPath(word, baseFolder)));
        if (!words[true].Any())
        {
            return line;
        }
        line.Options.FolderName = FolderList.Join(
            [.. FolderList.Split(line.Options.FolderName ?? "", folderExists), .. words[true].Select(word => FullPath(word, baseFolder))]);
        return line with { Files = [.. words[false]] };
    }

    /// <summary>True when a search or view option was given (program options don't count).</summary>
    public static bool HasSearchOptions(AppCommandLine items) =>
        OptionTable.Keys.Any(name => !ProgramOptions.Contains(name) && CommandLineParser.IsGiven(items, name));

    /// <summary>True when the command line has work to do: commands, files, or search / view options.</summary>
    public static bool HasWork(CommandLineResult<AppCommandLine> commandLine) =>
        commandLine.Commands.Count > 0 || commandLine.Files.Count > 0 || HasSearchOptions(commandLine.Options);

    /// <summary>
    /// Which windows of the last exit are reopened: /ReopenLastSearches=true → all, =false → none; not given →
    /// none when the command line has work to do, else as in the settings ("Reopen last open searches": all,
    /// "Show last search result": the active one).
    /// </summary>
    public static (bool All, bool ActiveOnly) Reopen(bool? reopenOption, bool hasWork, AppConfig config) =>
        reopenOption is bool reopen ? (reopen, false)
        : hasWork ? (false, false)
        : (config.ReopenLastSearchesOnStart, config.ShowLastResultOnStart);

    /// <summary>
    /// Full path of a file named on the command line: relative names are taken from <paramref name="baseFolder"/>
    /// (the current folder for the program's own command line, the folder of the command file for its lines).
    /// </summary>
    public static string FullPath(string path, string baseFolder) => Path.GetFullPath(path, baseFolder);
}
