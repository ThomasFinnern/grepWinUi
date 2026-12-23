using System.Text.Json;
using System.Text.Json.Serialization;
using GrepWinUi.Core.AppData.Config;

namespace GrepWinUi.Core.AppData.Search;

/// <summary>
/// All inputs of the search properties form: search string, file names, folder name and their options.
/// Line counts before/after a match are not here; they belong to the result form's view options.
/// </summary>
public sealed class SearchQuery
{
    // --- Search string ---

    /// <summary>Text or regular expression to search for.</summary>
    public string SearchString { get; set; } = "";

    /// <summary>Match whole words only.</summary>
    public bool WholeWordsOnly { get; set; } = false;

    /// <summary>Upper and lower case must match.</summary>
    public bool MatchCase { get; set; } = false;

    /// <summary>The search string is a regular expression.</summary>
    public bool RegularExpression { get; set; } = false;

    /// <summary>Stop reading a file after its first match.</summary>
    public bool FirstMatchPerFileOnly { get; set; } = false;

    /// <summary>List the files that have no match.</summary>
    public bool ListFilesWithoutMatch { get; set; } = false;

    /// <summary>Show the lines that do not match.</summary>
    public bool NonMatchingLines { get; set; } = false;

    /// <summary>Search only in the files of the current result.</summary>
    public bool OnlyInFilesOfCurrentResult { get; set; } = false;

    /// <summary>The search string must match the whole line.</summary>
    public bool MatchWholeLine { get; set; } = false;

    /// <summary>Show file names only, no lines.</summary>
    public bool FileNamesOnly { get; set; } = false;

    /// <summary>Search only in the character positions <see cref="Columns"/> of each line.</summary>
    public bool OnlyInColumns { get; set; } = false;

    /// <summary>Columns (from 1), numbers and ranges, e.g. "10-20, 35-" (<see cref="Core.Search.LineParts"/>).</summary>
    public string Columns { get; set; } = "";

    /// <summary>Search only in the fields <see cref="Fields"/> of each line (e.g. CSV files).</summary>
    public bool OnlyInFields { get; set; } = false;

    /// <summary>Field numbers (from 1) and ranges, e.g. "2, 4-5".</summary>
    public string Fields { get; set; } = "";

    /// <summary>Separator of the fields: one character, "Tab" or "Blank".</summary>
    public string FieldSeparator { get; set; } = ";";

    /// <summary>Filter files by their modification date.</summary>
    public bool FilterByFileDate { get; set; } = false;

    /// <summary>Only files modified within the last <see cref="ModifiedWithinValue"/> units.</summary>
    public bool ModifiedWithinLast { get; set; } = false;

    /// <summary>Count for <see cref="ModifiedWithinLast"/>.</summary>
    public int ModifiedWithinValue { get; set; } = 1;

    /// <summary>Unit for <see cref="ModifiedWithinLast"/>.</summary>
    public TimeUnit ModifiedWithinUnit { get; set; } = TimeUnit.Days;

    /// <summary>Only files modified between <see cref="ModifiedFrom"/> and <see cref="ModifiedTo"/>.</summary>
    public bool ModifiedBetween { get; set; } = false;

    /// <summary>Start date of <see cref="ModifiedBetween"/>; null = no start.</summary>
    public DateTime? ModifiedFrom { get; set; } = null;

    /// <summary>End date of <see cref="ModifiedBetween"/>; null = no end.</summary>
    public DateTime? ModifiedTo { get; set; } = null;

    // --- File names ---

    /// <summary>File name patterns, space separated (e.g. "*.cs *.md").</summary>
    public string FileNames { get; set; } = "*.*";

    /// <summary>The file names are regular expressions.</summary>
    public bool FileNamesAsRegex { get; set; } = false;

    /// <summary>Search inside ZIP archives.</summary>
    public bool SearchInsideZipArchives { get; set; } = false;

    /// <summary>Skip binary files.</summary>
    public bool SkipBinaryFiles { get; set; } = false;

    /// <summary>Search only binary files.</summary>
    public bool OnlyBinaryFiles { get; set; } = false;

    /// <summary>Skip files with the extensions in <see cref="SkippedExtensions"/>.</summary>
    public bool SkipByExtension { get; set; } = false;

    /// <summary>Extensions to skip, space separated (e.g. "*.exe *.dll").</summary>
    public string SkippedExtensions { get; set; } = "";

    // --- Folder name ---

    /// <summary>Folder names to search in, space separated (names with spaces in quotes).</summary>
    public string FolderName { get; set; } = "";

    /// <summary>Search in subfolders too.</summary>
    public bool IncludeSubfolders { get; set; } = true;

    /// <summary>Search only <see cref="MaxFolderDepth"/> levels of subfolders (with <see cref="IncludeSubfolders"/>).</summary>
    public bool LimitFolderDepth { get; set; } = false;

    /// <summary>Levels below each start folder for <see cref="LimitFolderDepth"/>: 1 = the start folder and its direct subfolders.</summary>
    public int MaxFolderDepth { get; set; } = 1;

    /// <summary>Filter files by <see cref="FolderNamePattern"/> on their path below the start folder.</summary>
    public bool FolderNamesAsRegex { get; set; } = false;

    /// <summary>Regular expression for <see cref="FolderNamesAsRegex"/> (see <see cref="RegularExpressionOn"/>).</summary>
    public string FolderNamePattern { get; set; } = "";

    /// <summary>What the folder regular expression is matched against.</summary>
    public RegexTarget RegularExpressionOn { get; set; } = RegexTarget.PathAndFileName;

    /// <summary>Filter folders by a regular expression on their base (last) name.</summary>
    public bool BaseNameAsRegex { get; set; } = false;

    /// <summary>Regular expression for <see cref="BaseNameAsRegex"/>.</summary>
    public string BaseNamePattern { get; set; } = "";

    /// <summary>Skip the folders in <see cref="SkippedFolders"/>.</summary>
    public bool SkipFolders { get; set; } = false;

    /// <summary>Folder names to skip, space separated (e.g. ".git bin obj"), or one regular expression (<see cref="SkipFoldersAsRegex"/>).</summary>
    public string SkippedFolders { get; set; } = "";

    /// <summary><see cref="SkippedFolders"/> is one regular expression on the folder name and on the path below the start folder.</summary>
    public bool SkipFoldersAsRegex { get; set; } = false;

    // --- General ---

    /// <summary>Count the files before searching to show progress in %.</summary>
    public bool CountFilesFirst { get; set; } = false;

    // --- Replace (Search → Replace; kept with the query, as in the old program) ---

    /// <summary>Text put in place of each hit; with "Regular expression" also <c>$1</c>, <c>${name}</c> … (<see cref="Replace.Replacement"/>).</summary>
    public string ReplaceString { get; set; } = "";

    /// <summary>Ask before each file is changed.</summary>
    public bool ConfirmEachFile { get; set; } = false;

    /// <summary>Keep a copy of the original file ("name.ext.bk!") when the original file is replaced.</summary>
    public bool CreateBackup { get; set; } = true;

    /// <summary>Write into the original file; false: write a new file "name.New.ext" next to it.</summary>
    public bool ReplaceOriginalFile { get; set; } = true;

    /// <summary>Put the backups into <see cref="BackupFolder"/> instead of next to the files.</summary>
    public bool UseBackupFolder { get; set; } = false;

    /// <summary>Folder for the backups (with <see cref="UseBackupFolder"/>).</summary>
    public string BackupFolder { get; set; } = "";

    /// <summary>New query with the defaults, "Count files first" taken from the settings.</summary>
    public static SearchQuery CreateDefault(AppConfig config) => new() { CountFilesFirst = config.ShowProgressInPercent };

    /// <summary>Independent deep copy.</summary>
    public SearchQuery Copy() =>
        JsonSerializer.Deserialize<SearchQuery>(JsonSerializer.Serialize(this))!;
}

/// <summary>What the folder names RegEx is matched against (always the part below the start folder).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RegexTarget>))]
public enum RegexTarget
{
    /// <summary>Subfolder path and file name, e.g. <c>src\tests\a.cs</c>.</summary>
    PathAndFileName,

    /// <summary>Subfolder path only, e.g. <c>src\tests</c> ("" for files in the start folder).</summary>
    PathName,
}

/// <summary>Time unit of the "modified within last" file date filter.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TimeUnit>))]
public enum TimeUnit
{
    /// <summary>Seconds.</summary>
    Seconds,

    /// <summary>Minutes.</summary>
    Minutes,

    /// <summary>Hours.</summary>
    Hours,

    /// <summary>Days.</summary>
    Days,

    /// <summary>Weeks.</summary>
    Weeks,

    /// <summary>Months.</summary>
    Months,

    /// <summary>Years.</summary>
    Years,
}
