using System.Text;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Replace;

/// <summary>Texts of Search → Replace: the confirmation before writing, the question per file, the report and the status bar.</summary>
public static class ReplaceText
{
    /// <summary>Most problems listed in <see cref="Report"/>; the rest is counted.</summary>
    public const int MaxListedProblems = 10;

    /// <summary>
    /// The one confirmation before anything is written: what is replaced by what, in how many files and
    /// hits, where the result goes and where the backups go. Files inside ZIP files are not counted, only named.
    /// </summary>
    public static string Confirmation(SearchQuery query, SearchResult result)
    {
        List<FileResult> files = [.. result.Files.Where(file => !ZipFiles.IsInside(file.Path))];
        int hits = files.Sum(file => file.Lines.Sum(line => line.Hits.Count));
        StringBuilder text = new();
        text.AppendLine($"Replace '{result.Query.SearchString}' by '{query.ReplaceString}'")
            .AppendLine($"at {hits} hits in {files.Count} files of the current result?")
            .AppendLine();
        if (files.Count < result.Files.Count)
        {
            text.AppendLine($"{result.Files.Count - files.Count} files inside ZIP files are not changed.");
        }
        if (!query.ReplaceOriginalFile)
        {
            text.AppendLine("The original files stay unchanged; the changed text goes to new files \"name.New.ext\" next to them.");
        }
        else if (!query.CreateBackup)
        {
            text.AppendLine("The original files are changed. No backup is made!");
        }
        else if (query.UseBackupFolder && query.BackupFolder.Trim().Length > 0)
        {
            text.AppendLine($"The original files are changed; backups \"name.ext{Replacer.BackupExtension}\" go to '{query.BackupFolder.Trim()}'.");
        }
        else
        {
            text.AppendLine($"The original files are changed; backups \"name.ext{Replacer.BackupExtension}\" go next to them.");
        }
        if (query.ConfirmEachFile)
        {
            text.AppendLine("You are asked again before each file.");
        }
        return text.ToString().TrimEnd();
    }

    /// <summary>Question before one file ("Confirm each file"): Yes = replace, No = skip, Cancel = stop.</summary>
    public static string FileQuestion(FileResult file) =>
        $"Replace {file.Lines.Sum(line => line.Hits.Count)} hits in\n{file.Path} ?\n\n"
        + "Yes: replace in this file   No: skip this file   Cancel: stop";

    /// <summary>
    /// Report at the end: files changed and hits replaced, skipped files, "cancelled", the problems (at most
    /// <see cref="MaxListedProblems"/>) and a hint that the shown result still has the old lines.
    /// </summary>
    public static string Report(ReplaceReport report, int totalFiles)
    {
        StringBuilder text = new();
        text.AppendLine($"Replaced {report.HitsReplaced} hits in {report.FilesChanged} of {totalFiles} files.");
        int skipped = report.Files.Count(file => file.Skipped);
        if (skipped > 0)
        {
            text.AppendLine($"Skipped by you: {skipped} files.");
        }
        if (report.Cancelled)
        {
            text.AppendLine($"Cancelled: {totalFiles - report.Files.Count} files were not handled.");
        }
        List<string> problems = [.. report.Problems];
        if (problems.Count > 0)
        {
            text.AppendLine().AppendLine($"Not changed ({problems.Count}):");
            foreach (string problem in problems.Take(MaxListedProblems))
            {
                text.AppendLine(problem);
            }
            if (problems.Count > MaxListedProblems)
            {
                text.AppendLine($"… and {problems.Count - MaxListedProblems} more.");
            }
        }
        text.AppendLine().Append("The window still shows the result before the replace; Search → Restart search (Alt+R) shows the new state.");
        return text.ToString();
    }

    /// <summary>Question before a window with a running replace is closed.</summary>
    public static string CloseQuestion(string searchString) =>
        $"Replacing '{searchString}' is still running.\n\nClosing stops it after the current file: some files are then changed and others not.\n\nStop the replace and close?";

    /// <summary>Status bar while replacing: "Replacing 'foo'", the current file, files done / all, percent.</summary>
    public static SearchStatus Running(string searchString, int done, IReadOnlyList<FileResult> files, TimeSpan elapsed)
    {
        string current = done < files.Count ? files[done].Path : "";
        return new SearchStatus(
            $"Replacing '{searchString}'",
            current,
            SearchStatus.LastFolderName(Path.GetDirectoryName(current) ?? ""),
            $"{done} / {files.Count}",
            SearchStatus.TimeText(elapsed),
            IsRunning: true,
            SearchStatus.PercentOf(done, files.Count));
    }

    /// <summary>Status bar after the replace: "Replace done" / "Replace cancelled" and the counts.</summary>
    public static SearchStatus Done(ReplaceReport report, int totalFiles, TimeSpan elapsed) => new(
        report.Cancelled ? "Replace cancelled" : "Replace done",
        $"Replaced {report.HitsReplaced} hits in {report.FilesChanged} files"
            + (report.Problems.Any() ? $", {report.Problems.Count()} files not changed" : ""),
        "",
        $"{report.Files.Count} / {totalFiles}",
        SearchStatus.TimeText(elapsed),
        IsRunning: false);
}
