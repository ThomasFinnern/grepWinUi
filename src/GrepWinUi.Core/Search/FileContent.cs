using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.Search;

/// <summary>Whole content of one file for the file view, with the hits of a search.</summary>
/// <param name="Path">Full path of the file (also inside a ZIP file, <see cref="ZipFiles"/>).</param>
/// <param name="Lines">All lines (up to the limits of <see cref="Load"/>), each with its hits (none for most lines).</param>
/// <param name="Problem">Text when the file can't be read, is cut or can't be searched; else null.</param>
public sealed record FileContent(string Path, IReadOnlyList<LineMatch> Lines, string? Problem)
{
    /// <summary>Most lines shown.</summary>
    public const int MaxLines = 100_000;

    /// <summary>Most characters shown.</summary>
    public const int MaxCharacters = 10_000_000;

    /// <summary>Number of hits in all lines.</summary>
    public int HitCount { get; } = Lines.Sum(line => line.Hits.Count);

    /// <summary>Line number of hit <paramref name="hitIndex"/> (from 0); 1 when there is no such hit.</summary>
    public int LineOfHit(int hitIndex)
    {
        foreach (LineMatch line in Lines)
        {
            if (hitIndex < line.Hits.Count)
            {
                return line.LineNumber;
            }
            hitIndex -= line.Hits.Count;
        }
        return 1;
    }

    /// <summary>
    /// Reads the file again with its own encoding (<see cref="FileKind"/>) and searches its lines with the search
    /// string options of <paramref name="query"/>, so the hits are right even when the file has changed since the
    /// search. No hits for "Non matching lines" and "List files without match". Never throws except when cancelled.
    /// </summary>
    /// <exception cref="OperationCanceledException">Cancelled.</exception>
    public static FileContent Load(string path, SearchQuery query, CancellationToken cancel = default,
        int maxLines = MaxLines, int maxCharacters = MaxCharacters)
    {
        List<LineMatch> lines = [];
        string? problem = null;
        LineMatcher? matcher = CreateMatcher(query, ref problem);
        try
        {
            using FileSource source = new();
            FileKind kind = source.DetectKind(path);
            using Stream stream = source.Open(path);
            using StreamReader reader = new(stream, kind.Encoding, detectEncodingFromByteOrderMarks: !kind.IsBinary);
            int charactersLeft = maxCharacters;
            while (reader.ReadLine() is string read)
            {
                cancel.ThrowIfCancellationRequested();
                if (lines.Count >= maxLines || charactersLeft <= 0)
                {
                    problem = $"The file is too large: only its first {lines.Count} lines are shown.";
                    break;
                }

                string line = kind.IsBinary ? FileKind.ShowControlCharacters(read) : read;
                IReadOnlyList<Hit> hits = Find(ref matcher, line, ref problem);
                if (line.Length > charactersLeft)
                {
                    line = line[..charactersLeft];
                    hits = [.. hits.Where(hit => hit.Start + hit.Length <= line.Length)];
                    problem = $"The file is too large: it is cut in line {lines.Count + 1}.";
                    lines.Add(new LineMatch(lines.Count + 1, line, hits));
                    break;
                }
                charactersLeft -= line.Length;
                lines.Add(new LineMatch(lines.Count + 1, line, hits));
            }
        }
        catch (Exception ex) when (ZipFiles.IsReadError(ex))
        {
            problem = $"File not readable: {ex.Message}";
        }
        return new FileContent(path, lines, problem);
    }

    private static LineMatcher? CreateMatcher(SearchQuery query, ref string? problem)
    {
        ResultMode mode = ResultMode.Of(query);
        if (mode.NonMatchingLines || mode.FilesWithoutMatch || query.SearchString.Length == 0)
        {
            return null;
        }
        try
        {
            return LineMatcher.Create(query);
        }
        catch (ArgumentException ex)
        {
            problem = $"Invalid regular expression: {ex.Message}";
            return null;
        }
    }

    /// <summary>Hits of a line; a too slow regular expression ends the marking, the rest is shown without hits.</summary>
    private static IReadOnlyList<Hit> Find(ref LineMatcher? matcher, string line, ref string? problem)
    {
        try
        {
            return matcher?.Find(line) ?? [];
        }
        catch (RegexMatchTimeoutException)
        {
            matcher = null;
            problem = "Regular expression too slow: not all hits are marked.";
            return [];
        }
    }
}
