using System.Text;
using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Replace;

/// <summary>Answer to "replace in this file?" ("Confirm each file").</summary>
public enum ReplaceAnswer
{
    /// <summary>Replace in this file.</summary>
    Yes,

    /// <summary>Leave this file unchanged, go on with the next one.</summary>
    No,

    /// <summary>Stop: this and all further files stay unchanged.</summary>
    Cancel,
}

/// <summary>What happened to one file.</summary>
/// <param name="Path">The file of the result.</param>
/// <param name="Replaced">Number of hits replaced (0 when nothing was written).</param>
/// <param name="WrittenFile">File written: the original or "name.New.ext"; null when nothing was written.</param>
/// <param name="BackupFile">Backup copy of the original; null without one.</param>
/// <param name="Problem">Why the file was not changed; null when it was changed or skipped.</param>
/// <param name="Skipped">True when the user answered No for this file.</param>
public sealed record FileReplaceOutcome(
    string Path, int Replaced, string? WrittenFile, string? BackupFile, string? Problem, bool Skipped = false);

/// <summary>Result of a replace over the files of a search result.</summary>
/// <param name="Files">One outcome per handled file, in result order.</param>
/// <param name="Cancelled">True when the user or the cancel token stopped it; the remaining files were not handled.</param>
public sealed record ReplaceReport(IReadOnlyList<FileReplaceOutcome> Files, bool Cancelled)
{
    /// <summary>Files that were written.</summary>
    public int FilesChanged => Files.Count(file => file.WrittenFile is not null);

    /// <summary>Hits replaced in all files.</summary>
    public int HitsReplaced => Files.Sum(file => file.Replaced);

    /// <summary>Problem texts of the files that could not be changed.</summary>
    public IEnumerable<string> Problems => Files.Where(file => file.Problem is not null).Select(file => file.Problem!);
}

/// <summary>
/// Search → Replace: puts <see cref="SearchQuery.ReplaceString"/> in place of the hits stored in the search
/// result (as in the old program; no new search), with the text of groups (<see cref="Replacement"/>). Safer than the old program:
/// each stored line must still be the same in the file (else the file is skipped: changed since the search),
/// binary files and files whose text can't be written back unchanged are skipped, the encoding, byte order
/// mark and line ends of the file stay as they are, and a file is written to a temp file first.
/// </summary>
public static class Replacer
{
    /// <summary>End of a backup file name: "a.cs" → "a.cs.bk!".</summary>
    public const string BackupExtension = ".bk!";

    /// <summary>
    /// Why the result of <paramref name="query"/> can't be used for a replace (its lines have no hits:
    /// "Non matching lines", "List files without match", "File names only"); null when it can.
    /// </summary>
    public static string? CannotReplaceReason(SearchQuery query)
    {
        ResultMode mode = ResultMode.Of(query);
        return mode.FilesWithoutMatch ? "The result lists files without match: there is nothing to replace."
            : mode.NonMatchingLines ? "The result shows lines without match: there is nothing to replace."
            : mode.FileNamesOnly ? "The result has file names only, no lines with hits."
            : null;
    }

    /// <summary>"c:\src\a.cs" → "c:\src\a.New.cs": the file written when the original file is not replaced.</summary>
    public static string NewFilePath(string path) => Path.Combine(
        Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path) + ".New" + Path.GetExtension(path));

    /// <summary>
    /// Backup of <paramref name="path"/>: "name.ext.bk!" next to the file, or in <see cref="SearchQuery.BackupFolder"/>
    /// with <see cref="SearchQuery.UseBackupFolder"/>. A name already used in this replace (<paramref name="used"/>,
    /// e.g. two "a.cs" from different folders in one backup folder) gets a number: "a.cs.2.bk!".
    /// </summary>
    public static string BackupPath(string path, SearchQuery query, ISet<string> used)
    {
        string folder = query.UseBackupFolder && query.BackupFolder.Trim().Length > 0
            ? query.BackupFolder.Trim()
            : Path.GetDirectoryName(path) ?? "";
        string name = Path.GetFileName(path);
        string backup = Path.Combine(folder, name + BackupExtension);
        for (int number = 2; !used.Add(backup); number++)
        {
            backup = Path.Combine(folder, $"{name}.{number}{BackupExtension}");
        }
        return backup;
    }

    /// <summary>Line text with each hit replaced by the text <paramref name="replacement"/> gives for it (hits in order, not overlapping).</summary>
    public static string ReplaceInLine(LineMatch line, Func<Hit, string> replacement)
    {
        StringBuilder text = new(line.Text.Length);
        int position = 0;
        foreach (Hit hit in line.Hits.OrderBy(hit => hit.Start))
        {
            if (hit.Start < position)
            {
                continue;
            }
            text.Append(line.Text, position, hit.Start - position).Append(replacement(hit));
            position = hit.Start + hit.Length;
        }
        return text.Append(line.Text, position, line.Text.Length - position).ToString();
    }

    /// <summary>
    /// Replaces in all <paramref name="files"/> (the files of a search result) one after the other.
    /// With <see cref="SearchQuery.ConfirmEachFile"/> <paramref name="confirm"/> is asked before each file
    /// (No: skipped, Cancel: stop; not asked for files inside a ZIP file, they are never changed). <paramref name="cancel"/> stops between files.
    /// </summary>
    /// <param name="files">Files of the search result.</param>
    /// <param name="query">Replace string and options.</param>
    /// <param name="confirm">Asked before each file.</param>
    /// <param name="cancel">Stops between files.</param>
    /// <param name="progress">Gets the number of files handled so far after each file.</param>
    /// <param name="searched">Query that found the hits, for the groups; null = <paramref name="query"/>.</param>
    public static ReplaceReport ReplaceAll(
        IReadOnlyList<FileResult> files, SearchQuery query, Func<FileResult, ReplaceAnswer>? confirm,
        CancellationToken cancel, IProgress<int>? progress = null, SearchQuery? searched = null)
    {
        Replacement replacement = new(query.ReplaceString, searched ?? query);
        List<FileReplaceOutcome> outcomes = [];
        HashSet<string> usedBackups = new(StringComparer.OrdinalIgnoreCase);
        foreach (FileResult file in files)
        {
            if (cancel.IsCancellationRequested)
            {
                return new ReplaceReport(outcomes, Cancelled: true);
            }
            if (query.ConfirmEachFile && confirm is not null && file.Lines.Count > 0 && !ZipFiles.IsInside(file.Path))
            {
                ReplaceAnswer answer = confirm(file);
                if (answer == ReplaceAnswer.Cancel)
                {
                    return new ReplaceReport(outcomes, Cancelled: true);
                }
                if (answer == ReplaceAnswer.No)
                {
                    outcomes.Add(new FileReplaceOutcome(file.Path, 0, null, null, null, Skipped: true));
                    progress?.Report(outcomes.Count);
                    continue;
                }
            }
            outcomes.Add(ReplaceInFile(file, query, usedBackups, replacement));
            progress?.Report(outcomes.Count);
        }
        return new ReplaceReport(outcomes, Cancelled: false);
    }

    /// <summary>
    /// Replaces the stored hits of one file. Never throws: a file that can't be changed gives an outcome with
    /// <see cref="FileReplaceOutcome.Problem"/> and stays unchanged.
    /// </summary>
    public static FileReplaceOutcome ReplaceInFile(FileResult file, SearchQuery query, ISet<string>? usedBackups = null, Replacement? replacement = null)
    {
        replacement ??= new Replacement(query.ReplaceString, query);
        string path = file.Path;
        FileReplaceOutcome Problem(string text) => new(path, 0, null, null, $"Not replaced in '{path}': {text}");

        if (file.Lines.Count == 0 || file.Lines.All(line => line.Hits.Count == 0))
        {
            return Problem("no hits in the result.");
        }
        if (ZipFiles.IsInside(path))
        {
            return Problem("the file is inside a ZIP file.");
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            FileKind kind = FileKind.Detect(bytes.AsSpan(0, Math.Min(bytes.Length, FileKind.SampleSize)));
            if (kind.IsBinary)
            {
                return Problem("binary file.");
            }

            Encoding encoding = kind.Encoding;
            byte[] preamble = encoding.GetPreamble();
            bool hasBom = preamble.Length > 0 && bytes.AsSpan().StartsWith(preamble);
            int start = hasBom ? preamble.Length : 0;
            string text = encoding.GetString(bytes, start, bytes.Length - start);
            if (!encoding.GetBytes(text).AsSpan().SequenceEqual(bytes.AsSpan(start)))
            {
                return Problem($"its text can't be written back unchanged in the encoding {encoding.WebName}.");
            }

            List<(string Line, string End)> lines = SplitLines(text);
            int replaced = 0;
            foreach (LineMatch match in file.Lines)
            {
                int index = match.LineNumber - 1;
                if (index < 0 || index >= lines.Count || lines[index].Line != match.Text)
                {
                    return Problem($"line {match.LineNumber} differs from the search result (file changed since the search, or line too long).");
                }
                if (replacement.InLine(match) is not string newLine)
                {
                    return Problem($"line {match.LineNumber}: its hits were not found again.");
                }
                lines[index] = (newLine, lines[index].End);
                replaced += match.Hits.Count;
            }

            StringBuilder newText = new(text.Length);
            foreach ((string line, string end) in lines)
            {
                newText.Append(line).Append(end);
            }
            byte[] newBytes = [.. (hasBom ? preamble : []), .. encoding.GetBytes(newText.ToString())];

            string target = query.ReplaceOriginalFile ? path : NewFilePath(path);
            string? backup = null;
            if (query.ReplaceOriginalFile && query.CreateBackup)
            {
                backup = BackupPath(path, query, usedBackups ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                File.Copy(path, backup, overwrite: true);
            }
            WriteViaTempFile(target, newBytes);
            return new FileReplaceOutcome(path, replaced, target, backup, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or RegexMatchTimeoutException)
        {
            return Problem(ex.Message);
        }
    }

    /// <summary>
    /// Lines of a text with their line ends ("\r\n", "\n", "\r" or "" for the last line), split like
    /// <see cref="StreamReader.ReadLine"/> during the search, so line numbers fit.
    /// </summary>
    public static List<(string Line, string End)> SplitLines(string text)
    {
        List<(string, string)> lines = [];
        int lineStart = 0;
        for (int index = 0; index < text.Length; index++)
        {
            char c = text[index];
            if (c != '\r' && c != '\n')
            {
                continue;
            }
            string end = c == '\r' && index + 1 < text.Length && text[index + 1] == '\n' ? "\r\n" : c.ToString();
            lines.Add((text[lineStart..index], end));
            index += end.Length - 1;
            lineStart = index + 1;
        }
        if (lineStart < text.Length)
        {
            lines.Add((text[lineStart..], ""));
        }
        return lines;
    }

    /// <summary>Writes a temp file next to <paramref name="target"/>, then moves it over the target.</summary>
    private static void WriteViaTempFile(string target, byte[] bytes)
    {
        string temp = target + ".grepWinUi.tmp";
        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }
}
