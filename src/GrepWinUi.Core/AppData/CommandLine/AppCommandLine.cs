using CommandLine;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.AppData.CommandLine;

/// <summary>
/// Command line items of grepWinUi (parsed by lib_CommandLine). Search options carry the names of the
/// <see cref="SearchQuery"/> fields, view options the names of <see cref="Config.ResultViewOptions"/> fields
/// (copied by name: <see cref="CommandLineMapping"/>); null = not given. A new option needs a line
/// in the option table.
/// </summary>
[Command(OpenQueryCommand, "Take the search from a query file; options on the same line win over the file", ValueName = "file")]
[Command(SaveQueryCommand, "Save the search built so far as query file (*.json), also without Search", ValueName = "file")]
[Command(SearchCommand, "Search with the options given so far, in a new result window (waits until done)")]
[Command(ReplaceCommand, "Replace in the result of the last Search (asks once before writing)")]
[Command(SaveResultCommand, "Save the result of the last Search as file (*.result.json)", ValueName = "file")]
[Command(SaveTextCommand, "Save the result of the last Search as text file (*.txt)", ValueName = "file")]
[Command(SaveHtmlCommand, "Save the matching lines of the last Search as web page (*.html)", ValueName = "file")]
[Command(SaveFileListHtmlCommand, "Save the file list of the last Search as web page (*.html)", ValueName = "file")]
[Command(SavePdfCommand, "Save the result of the last Search as PDF file (*.pdf)", ValueName = "file")]
[Command(CmdFileCommand, "Run the command lines of a file (// starts a comment line)", ValueName = "file")]
public sealed class AppCommandLine
{
    /// <summary>Command "OpenQuery=file".</summary>
    public const string OpenQueryCommand = "OpenQuery";

    /// <summary>Command "SaveQuery=file".</summary>
    public const string SaveQueryCommand = "SaveQuery";

    /// <summary>Command "Search".</summary>
    public const string SearchCommand = "Search";

    /// <summary>Command "Replace".</summary>
    public const string ReplaceCommand = "Replace";

    /// <summary>Command "SaveResult=file".</summary>
    public const string SaveResultCommand = "SaveResult";

    /// <summary>Command "SaveText=file".</summary>
    public const string SaveTextCommand = "SaveText";

    /// <summary>Command "SaveHtml=file" (matching lines).</summary>
    public const string SaveHtmlCommand = "SaveHtml";

    /// <summary>Command "SaveFileListHtml=file".</summary>
    public const string SaveFileListHtmlCommand = "SaveFileListHtml";

    /// <summary>Command "SavePdf=file".</summary>
    public const string SavePdfCommand = "SavePdf";

    /// <summary>Command "CmdFile=file".</summary>
    public const string CmdFileCommand = "CmdFile";

    // --- Search string ---

    /// <summary>See <see cref="SearchQuery.SearchString"/>.</summary>
    [Option("Text or regular expression to search for")]
    public string? SearchString { get; set; }

    /// <summary>See <see cref="SearchQuery.WholeWordsOnly"/>.</summary>
    [Option("Match whole words only")]
    public bool? WholeWordsOnly { get; set; }

    /// <summary>See <see cref="SearchQuery.MatchCase"/>.</summary>
    [Option("Upper and lower case must match")]
    public bool? MatchCase { get; set; }

    /// <summary>See <see cref="SearchQuery.RegularExpression"/>.</summary>
    [Option("The search string is a regular expression")]
    public bool? RegularExpression { get; set; }

    /// <summary>See <see cref="SearchQuery.FirstMatchPerFileOnly"/>.</summary>
    [Option("First match per file only")]
    public bool? FirstMatchPerFileOnly { get; set; }

    /// <summary>See <see cref="SearchQuery.ListFilesWithoutMatch"/>.</summary>
    [Option("List the files without match")]
    public bool? ListFilesWithoutMatch { get; set; }

    /// <summary>See <see cref="SearchQuery.NonMatchingLines"/>.</summary>
    [Option("Show the lines without match")]
    public bool? NonMatchingLines { get; set; }

    /// <summary>See <see cref="SearchQuery.MatchWholeLine"/>.</summary>
    [Option("The search string must match the whole line")]
    public bool? MatchWholeLine { get; set; }

    /// <summary>See <see cref="SearchQuery.FileNamesOnly"/>.</summary>
    [Option("File names only, no lines")]
    public bool? FileNamesOnly { get; set; }

    /// <summary>See <see cref="SearchQuery.OnlyInColumns"/>.</summary>
    [Option("Search only in the character positions of Columns")]
    public bool? OnlyInColumns { get; set; }

    /// <summary>See <see cref="SearchQuery.Columns"/>.</summary>
    [Option("Columns for OnlyInColumns, e.g. \"10-20, 35-\"")]
    public string? Columns { get; set; }

    /// <summary>See <see cref="SearchQuery.OnlyInFields"/>.</summary>
    [Option("Search only in Fields of lines with a separator (e.g. CSV)")]
    public bool? OnlyInFields { get; set; }

    /// <summary>See <see cref="SearchQuery.Fields"/>.</summary>
    [Option("Field numbers for OnlyInFields, e.g. \"2, 4-5\"")]
    public string? Fields { get; set; }

    /// <summary>See <see cref="SearchQuery.FieldSeparator"/>.</summary>
    [Option("Separator for OnlyInFields: one character, Tab or Blank")]
    public string? FieldSeparator { get; set; }

    // --- File date ---

    /// <summary>See <see cref="SearchQuery.FilterByFileDate"/>.</summary>
    [Option("Filter files by their modification date")]
    public bool? FilterByFileDate { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedWithinLast"/>.</summary>
    [Option("Only files modified within the last ModifiedWithinValue ModifiedWithinUnit")]
    public bool? ModifiedWithinLast { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedWithinValue"/>.</summary>
    [Option("Count for ModifiedWithinLast")]
    public int? ModifiedWithinValue { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedWithinUnit"/>.</summary>
    [Option("Unit for ModifiedWithinLast")]
    public TimeUnit? ModifiedWithinUnit { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedBetween"/>.</summary>
    [Option("Only files modified between ModifiedFrom and ModifiedTo")]
    public bool? ModifiedBetween { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedFrom"/>.</summary>
    [Option("Start date of ModifiedBetween")]
    public DateTime? ModifiedFrom { get; set; }

    /// <summary>See <see cref="SearchQuery.ModifiedTo"/>.</summary>
    [Option("End date of ModifiedBetween")]
    public DateTime? ModifiedTo { get; set; }

    // --- File names ---

    /// <summary>See <see cref="SearchQuery.FileNames"/>.</summary>
    [Option("File name patterns, space separated, e.g. \"*.cs *.md\"")]
    public string? FileNames { get; set; }

    /// <summary>See <see cref="SearchQuery.FileNamesAsRegex"/>.</summary>
    [Option("File names are a regular expression")]
    public bool? FileNamesAsRegex { get; set; }

    /// <summary>See <see cref="SearchQuery.SearchInsideZipArchives"/>.</summary>
    [Option("Search the files inside ZIP files too")]
    public bool? SearchInsideZipArchives { get; set; }

    /// <summary>See <see cref="SearchQuery.SkipBinaryFiles"/>.</summary>
    [Option("Skip binary files")]
    public bool? SkipBinaryFiles { get; set; }

    /// <summary>See <see cref="SearchQuery.OnlyBinaryFiles"/>.</summary>
    [Option("Only binary files")]
    public bool? OnlyBinaryFiles { get; set; }

    /// <summary>See <see cref="SearchQuery.SkipByExtension"/>.</summary>
    [Option("Skip the extensions in SkippedExtensions")]
    public bool? SkipByExtension { get; set; }

    /// <summary>See <see cref="SearchQuery.SkippedExtensions"/>.</summary>
    [Option("Extensions to skip, space separated, e.g. \"exe dll\"")]
    public string? SkippedExtensions { get; set; }

    // --- Folders ---

    /// <summary>See <see cref="SearchQuery.FolderName"/>.</summary>
    [Option("Folders to search, space separated (a folder with blanks in quotes)")]
    public string? FolderName { get; set; }

    /// <summary>See <see cref="SearchQuery.IncludeSubfolders"/>.</summary>
    [Option("Search in subfolders too")]
    public bool? IncludeSubfolders { get; set; }

    /// <summary>See <see cref="SearchQuery.LimitFolderDepth"/>.</summary>
    [Option("Search only MaxFolderDepth levels of subfolders")]
    public bool? LimitFolderDepth { get; set; }

    /// <summary>See <see cref="SearchQuery.MaxFolderDepth"/>.</summary>
    [Option("Levels of subfolders for LimitFolderDepth (1 = direct subfolders)")]
    public int? MaxFolderDepth { get; set; }

    /// <summary>See <see cref="SearchQuery.FolderNamesAsRegex"/>.</summary>
    [Option("Filter files by FolderNamePattern")]
    public bool? FolderNamesAsRegex { get; set; }

    /// <summary>See <see cref="SearchQuery.FolderNamePattern"/>.</summary>
    [Option("Regular expression for FolderNamesAsRegex")]
    public string? FolderNamePattern { get; set; }

    /// <summary>See <see cref="SearchQuery.RegularExpressionOn"/>.</summary>
    [Option("What FolderNamePattern is matched against")]
    public RegexTarget? RegularExpressionOn { get; set; }

    /// <summary>See <see cref="SearchQuery.BaseNameAsRegex"/>.</summary>
    [Option("Filter folders by BaseNamePattern on their last name")]
    public bool? BaseNameAsRegex { get; set; }

    /// <summary>See <see cref="SearchQuery.BaseNamePattern"/>.</summary>
    [Option("Regular expression for BaseNameAsRegex")]
    public string? BaseNamePattern { get; set; }

    /// <summary>See <see cref="SearchQuery.SkipFolders"/>.</summary>
    [Option("Skip the folders in SkippedFolders")]
    public bool? SkipFolders { get; set; }

    /// <summary>See <see cref="SearchQuery.SkippedFolders"/>.</summary>
    [Option("Folder names to skip, space separated, e.g. \".git bin obj\"")]
    public string? SkippedFolders { get; set; }

    /// <summary>See <see cref="SearchQuery.SkipFoldersAsRegex"/>.</summary>
    [Option("SkippedFolders is a regular expression (folder name or path below the start folder)")]
    public bool? SkipFoldersAsRegex { get; set; }

    /// <summary>See <see cref="SearchQuery.CountFilesFirst"/>.</summary>
    [Option("Count the files first (progress in %)")]
    public bool? CountFilesFirst { get; set; }

    // --- Replace ---

    /// <summary>See <see cref="SearchQuery.ReplaceString"/>.</summary>
    [Option("Text put in place of each hit (Replace); with RegularExpression $1, ${name} = text of a group, $$ = $")]
    public string? ReplaceString { get; set; }

    /// <summary>See <see cref="SearchQuery.ConfirmEachFile"/>.</summary>
    [Option("Replace asks before each file")]
    public bool? ConfirmEachFile { get; set; }

    /// <summary>See <see cref="SearchQuery.CreateBackup"/>.</summary>
    [Option("Replace keeps a backup name.ext.bk!")]
    public bool? CreateBackup { get; set; }

    /// <summary>See <see cref="SearchQuery.ReplaceOriginalFile"/>.</summary>
    [Option("Replace writes into the original file (else name.New.ext)")]
    public bool? ReplaceOriginalFile { get; set; }

    /// <summary>See <see cref="SearchQuery.UseBackupFolder"/>.</summary>
    [Option("Put the backups into BackupFolder")]
    public bool? UseBackupFolder { get; set; }

    /// <summary>See <see cref="SearchQuery.BackupFolder"/>.</summary>
    [Option("Folder for the backups")]
    public string? BackupFolder { get; set; }

    // --- View (result window) ---

    /// <summary>See <see cref="Config.ResultViewOptions.KeepLinesBefore"/>.</summary>
    [Option("Lines kept before a matching line")]
    public int? KeepLinesBefore { get; set; }

    /// <summary>See <see cref="Config.ResultViewOptions.KeepLinesAfter"/>.</summary>
    [Option("Lines kept after a matching line")]
    public int? KeepLinesAfter { get; set; }

    /// <summary>See <see cref="Config.ResultViewOptions.ShowLinesBefore"/>.</summary>
    [Option("Lines shown before a matching line (at most the kept lines)")]
    public int? ShowLinesBefore { get; set; }

    /// <summary>See <see cref="Config.ResultViewOptions.ShowLinesAfter"/>.</summary>
    [Option("Lines shown after a matching line (at most the kept lines)")]
    public int? ShowLinesAfter { get; set; }

    // --- Program ---

    /// <summary>Ends the program when all commands are done.</summary>
    [Option("Program ends when all commands are done")]
    public bool? CloseAfterCommandsDone { get; set; }

    /// <summary>Overrides Settings "Reopen last open searches" for this start.</summary>
    [Option("Reopen the windows of the last exit (default: no when the command line has work to do)")]
    public bool? ReopenLastSearches { get; set; }
}
