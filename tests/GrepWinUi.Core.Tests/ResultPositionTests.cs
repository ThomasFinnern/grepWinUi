using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Next / previous match and file in the result window.</summary>
public sealed class ResultPositionTests
{
    private static readonly ResultViewOptions View = new();

    [Fact]
    public void OnlyFile_PageAndNumbersOfThatFile()
    {
        SearchResult few = Result([2, 0, 0, 1]);
        LineMatch[] many = [.. Enumerable.Range(1, ResultPageHtml.MaxLines + 1).Select(number => new LineMatch(number, "a", [new Hit(0, 1)]))];
        SearchResult result = few with { Files = [few.Files[0], few.Files[1], new FileResult("f2", many), few.Files[3]] };
        string page = ResultPageHtml.MatchingLines(result, View, "", "white", onlyFile: 2);

        // All lines of the file, although they are too many for the page of all files.
        Assert.Equal(ResultPageHtml.MaxLines + 1, page.Split("<div class=\"Line\">").Length - 1);
        Assert.Contains($"id=\"{ResultPageScript.FileId(2)}\"", page);
        Assert.DoesNotContain($"id=\"{ResultPageScript.FileId(0)}\"", page);
        Assert.DoesNotContain("showAll", page);

        MatchStops stops = MatchStops.Of(result, View, allLines: true);
        Assert.Equal(0, stops.IndexOnPage(2, 2));
        Assert.Equal(ResultPageHtml.MaxLines, stops.IndexOnPage(ResultPageHtml.MaxLines + 2, 2));
        Assert.Equal(-1, stops.IndexOnPage(1, 2));
        Assert.Equal(-1, stops.IndexOnPage(ResultPageHtml.MaxLines + 3, 2));
        Assert.Equal(-1, stops.IndexOnPage(-1, 0));
        Assert.Equal(1, stops.IndexOnPage(1, null));
    }

    [Fact]
    public void MoveMatch_ThroughAllFilesStopsAtTheEnds()
    {
        // Hits per file: 2, 0, 0, 1
        MatchStops stops = MatchStops.Of(Result([2, 0, 0, 1]), View, allLines: false);
        ResultPosition first = new ResultPosition().MoveMatch(stops, 1);
        ResultPosition second = first.MoveMatch(stops, 1);
        ResultPosition third = second.MoveMatch(stops, 1);

        Assert.Equal([new(0, 0), new(0, 1), new(3, 2)], new[] { first, second, third });
        Assert.Equal(third with { Note = "Last match" }, third.MoveMatch(stops, 1));
        Assert.Equal(second, third.MoveMatch(stops, 1).MoveMatch(stops, -1));
        Assert.Equal(first with { Note = "First match" }, first.MoveMatch(stops, -1));
        Assert.Equal("Match 3 / 3     File 4 / 4     Last match", third.MoveMatch(stops, 1).Text(stops));
    }

    [Fact]
    public void MoveMatch_FromFile_FirstOfItOrLastBeforeIt()
    {
        MatchStops stops = MatchStops.Of(Result([2, 2, 2]), View, allLines: false);

        Assert.Equal(new ResultPosition(1, 2), new ResultPosition(1).MoveMatch(stops, 1));
        Assert.Equal(new ResultPosition(0, 1), new ResultPosition(1).MoveMatch(stops, -1));
        Assert.Equal("First match", new ResultPosition(0).MoveMatch(stops, -1).Note);
    }

    [Fact]
    public void MoveFile_StopsAtTheEnds_NoMatch()
    {
        Assert.Equal(new ResultPosition(0), new ResultPosition().MoveFile(2, 1));
        Assert.Equal(new ResultPosition(1), new ResultPosition(0, 5).MoveFile(2, 1));
        Assert.Equal(new ResultPosition(1, Note: "Last file"), new ResultPosition(1).MoveFile(2, 1));
        Assert.Equal(new ResultPosition(0, Note: "First file"), new ResultPosition(0).MoveFile(2, -1));
    }

    [Fact]
    public void CutPage_StopsAtLastShownMatch_AllAfterShowAll()
    {
        SearchResult result = Result([.. Enumerable.Repeat(1, ResultPageHtml.MaxLines + 2)]);
        MatchStops cut = MatchStops.Of(result, View, allLines: false);
        ResultPosition last = new ResultPosition(ResultPageHtml.MaxLines - 1).MoveMatch(cut, 1);

        Assert.Equal((ResultPageHtml.MaxLines, ResultPageHtml.MaxLines + 2, true), (cut.Count, cut.Total, cut.IsCut));
        Assert.Equal(ResultPageHtml.MaxLines - 1, last.Match);
        Assert.Contains("Show all", last.MoveMatch(cut, 1).Note);
        Assert.Contains("Show all", new ResultPosition(ResultPageHtml.MaxLines + 1).MoveMatch(cut, 1).Note);

        MatchStops all = MatchStops.Of(result, View, allLines: true);
        Assert.Equal(ResultPageHtml.MaxLines, last.On(all).MoveMatch(all, 1).Match);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(true, 2)]
    public void Stops_AreTheMarkedElementsOfThePage(bool whitespace, int linesAround)
    {
        ResultViewOptions view = new() { ShowWhitespace = whitespace, ShowLinesBefore = linesAround, ShowLinesAfter = linesAround };
        // The second hit is a part of a run of blanks: gone when the run is reduced.
        LineMatch line = new(5, "foo   foo", [new Hit(0, 3), new Hit(4, 1), new Hit(6, 3)]);
        SearchResult result = Result([]) with { Files = [new FileResult("a", [line], [new ContextLine(4, "x")]), new FileResult("b", [line])] };

        MatchStops stops = MatchStops.Of(result, view, allLines: false);

        Assert.Equal(Regex.Count(ResultPageHtml.MatchingLines(result, view, "", "white"), "class=\"Token\""), stops.Count);
        Assert.Equal(whitespace ? 6 : 4, stops.Count);
        Assert.Equal((0, 1), (stops.FileOf(stops.Count / 2 - 1), stops.FileOf(stops.Count / 2)));
    }

    [Fact]
    public void NonMatchingLines_LineByLine_NoLines_NoStops()
    {
        SearchResult lines = Result([0, 0]);
        lines = lines with
        {
            Query = new SearchQuery { NonMatchingLines = true },
            Files = [new FileResult("a", [new LineMatch(1, "x", []), new LineMatch(2, "y", [])])],
        };
        MatchStops stops = MatchStops.Of(lines, View, allLines: false);

        Assert.Equal(2, stops.Count);
        Assert.Equal("Line 1 / 2     File 1 / 1", new ResultPosition().MoveMatch(stops, 1).Text(stops));
        Assert.True(MatchStops.Exist(lines, View));
        Assert.False(MatchStops.Exist(lines, new ResultViewOptions { ShowFileContents = false }));
        Assert.False(MatchStops.Exist(lines with { Query = new SearchQuery { FileNamesOnly = true } }, View));
        Assert.False(MatchStops.Exist(lines with { Files = [] }, View));
    }

    private static SearchResult Result(int[] hitsPerFile) => new(
        new SearchQuery { SearchString = "a" },
        [.. hitsPerFile.Select((hits, index) => new FileResult($"f{index}",
            hits == 0 ? [] : [new LineMatch(1, new string('a', hits), [.. Enumerable.Range(0, hits).Select(start => new Hit(start, 1))])]))],
        hitsPerFile.Length, 1, hitsPerFile.Sum(), TimeSpan.Zero, false, []);
}
