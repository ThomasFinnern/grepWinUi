using GrepWinUi.Core.AppData.Config;

namespace GrepWinUi.Core.Search;

/// <summary>
/// The places "Next match" stops at in the matching lines page, in page order: the hits, or the lines with "Non matching
/// lines". Counted like <see cref="ResultPageHtml.MatchingLines"/> writes them, so number i is the i-th marked element.
/// </summary>
public sealed class MatchStops
{
    /// <summary>Number of the first stop of each file; one more entry at the end = number of all stops.</summary>
    private readonly int[] _starts;

    private MatchStops(int[] starts, int total, bool isCut, bool areLines) =>
        (_starts, Total, IsCut, AreLines) = (starts, total, isCut, areLines);

    /// <summary>Stops on the page.</summary>
    public int Count => _starts[^1];

    /// <summary>Stops of the whole result (more than <see cref="Count"/> when the page is cut).</summary>
    public int Total { get; }

    /// <summary>True when only the first lines are on the page (button "Show all").</summary>
    public bool IsCut { get; }

    /// <summary>True when the stops are lines ("Non matching lines"), not hits.</summary>
    public bool AreLines { get; }

    /// <summary>Number of files of the result.</summary>
    public int FileCount => _starts.Length - 1;

    /// <summary>False when the page has no lines (option File contents off, results without lines).</summary>
    public static bool Exist(SearchResult result, ResultViewOptions view) =>
        result.Files.Count > 0 && view.ShowFileContents && !ResultMode.Of(result.Query).NoLines;

    /// <summary>Stops of the page of <paramref name="result"/>.</summary>
    /// <param name="result">Shown result.</param>
    /// <param name="view">View options of the page.</param>
    /// <param name="allLines">True when the page shows all lines.</param>
    public static MatchStops Of(SearchResult result, ResultViewOptions view, bool allLines)
    {
        ResultMode mode = ResultMode.Of(result.Query);
        int maxLines = allLines ? int.MaxValue : ResultPageHtml.MaxLines;
        int[] starts = new int[result.Files.Count + 1];
        int written = 0;
        int stops = 0;
        bool cut = false;
        for (int file = 0; file < result.Files.Count; file++)
        {
            starts[file] = stops;
            if (!cut && Exist(result, view))
            {
                foreach (ResultPageHtml.ShownLine shown in ResultPageHtml.LinesOf(result.Files[file], view))
                {
                    if (written == maxLines)
                    {
                        cut = true;
                        break;
                    }
                    written++;
                    stops += shown.Match is not LineMatch line ? 0
                        : mode.NonMatchingLines ? 1
                        : (view.ShowWhitespace ? line : ResultPageHtml.ReduceBlanks(line)).Hits.Count;
                }
            }
        }
        starts[^1] = stops;
        return new MatchStops(starts, cut ? result.Files.Sum(mode.CountOf) : stops, cut, mode.NonMatchingLines);
    }

    /// <summary>First stop at or after the start of a file (<see cref="Count"/> when there is none).</summary>
    public int FirstFrom(int file) => _starts[file];

    /// <summary>
    /// Number of the marked element on a page that shows only file <paramref name="onlyFile"/> (null: all files); -1 when
    /// <paramref name="stop"/> is not on that page.
    /// </summary>
    public int IndexOnPage(int stop, int? onlyFile) =>
        onlyFile is not int file ? stop
        : stop >= _starts[file] && stop < _starts[file + 1] ? stop - _starts[file]
        : -1;

    /// <summary>File a stop belongs to.</summary>
    public int FileOf(int stop)
    {
        int index = Array.BinarySearch(_starts, stop + 1);
        // The last file that starts at or before the stop; files without stops share their start with the next one.
        return index >= 0 ? FirstEqual(index) - 1 : ~index - 1;
    }

    private int FirstEqual(int index)
    {
        while (index > 0 && _starts[index - 1] == _starts[index])
        {
            index--;
        }
        return index;
    }
}

/// <summary>Current place in a result window: a match, or a file (clicked or reached with Next / Previous file).</summary>
/// <param name="File">Index of the current file, -1 before the first move.</param>
/// <param name="Match">Number of the current match on the page (from 0), -1 for none.</param>
/// <param name="Note">Why the last move went no further, e.g. "Last match"; else empty.</param>
public sealed record ResultPosition(int File = -1, int Match = -1, string Note = "")
{
    /// <summary>
    /// Next (1) or previous (-1) match, also in another file. From a file: its first match, or the last one before it.
    /// Stays at the ends (<see cref="Note"/>).
    /// </summary>
    public ResultPosition MoveMatch(MatchStops stops, int step)
    {
        int target = Match >= 0 ? Match + step
            : File < 0 ? 0
            : stops.FirstFrom(File) + (step > 0 ? 0 : -1);
        string kind = stops.AreLines ? "line" : "match";
        return target < 0 ? this with { Note = $"First {kind}" }
            : target >= stops.Count ? this with { Note = stops.IsCut ? $"Last {kind} shown, \"Show all\" loads the rest" : $"Last {kind}" }
            : new ResultPosition(stops.FileOf(target), target);
    }

    /// <summary>Next (1) or previous (-1) file (the first one at the start); no match is current then. Stays at the ends.</summary>
    public ResultPosition MoveFile(int fileCount, int step)
    {
        int target = File < 0 ? 0 : File + step;
        return target < 0 ? this with { Note = "First file" }
            : target >= fileCount ? this with { Note = "Last file" }
            : new ResultPosition(target);
    }

    /// <summary>Same place after the page was built again; a match that is no longer there is dropped.</summary>
    public ResultPosition On(MatchStops stops) => new(File, Match < stops.Count ? Match : -1);

    /// <summary>E.g. "Match 12 / 3841     File 3 / 689     Last match".</summary>
    public string Text(MatchStops stops) => string.Join("     ", new[]
    {
        Match >= 0 ? $"{(stops.AreLines ? "Line" : "Match")} {Match + 1} / {stops.Total}" : "",
        File >= 0 ? $"File {File + 1} / {stops.FileCount}" : "",
        Note,
    }.Where(part => part.Length > 0));
}
