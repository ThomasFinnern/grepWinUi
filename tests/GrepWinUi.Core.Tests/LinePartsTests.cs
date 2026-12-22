using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>"Only in columns" and "Only in fields".</summary>
public sealed class LinePartsTests
{
    [Theory]
    [InlineData("2", "2-2")]
    [InlineData("4-5, 2", "2-2 4-5")]
    [InlineData("4 - 5;7 9-", "4-5 7-7 9-2147483647")]
    [InlineData("10-20,15-25,26", "10-25 26-26")]
    [InlineData("9-, 12", "9-2147483647")]
    [InlineData("", null)]
    [InlineData("0", null)]
    [InlineData("5-4", null)]
    [InlineData("-5", null)]
    [InlineData("1-2-3", null)]
    [InlineData("two", null)]
    public void Ranges(string text, string? expected)
    {
        IReadOnlyList<(int From, int To)>? ranges = LineParts.Ranges(text);

        Assert.Equal(expected, ranges is null ? null : string.Join(' ', ranges.Select(range => $"{range.From}-{range.To}")));
    }

    [Theory]
    [InlineData("1-3", "abc")]
    [InlineData("3-4, 6-", "cd|f")]
    [InlineData("6", "f")]
    [InlineData("7-9", "")]
    public void Columns(string columns, string expected) => Assert.Equal(expected, Parts(ByColumns(columns), "abcdef"));

    [Theory]
    [InlineData(";", "2", "a;bb;c", "bb")]
    [InlineData(";", "1,3-", "a;bb;c;d", "a|c|d")]
    [InlineData(";", "4", "a;bb;c", "")]
    [InlineData(";", "2-3", "a;;", "<empty>|<empty>")]
    [InlineData(";", "1", "", "<empty>")]
    [InlineData(";", "1-", "\"Miller; John\";Berlin", "Miller; John|Berlin")]
    [InlineData(";", "1-", "\"5\"\" pipe; x\";y", "5\"\" pipe; x|y")]
    [InlineData(";", "1-", "\"open;y", "\"open|y")]
    [InlineData(";", "1-", "5\";y\"", "5\"|y\"")]
    [InlineData(";", "1-", "\"\";\"", "<empty>|\"")]
    [InlineData("Tab", "2", "a b\tc d", "c d")]
    [InlineData("\t", "2", "a\tc", "c")]
    [InlineData("blank", "1-", "  a   bb c  ", "a|bb|c")]
    [InlineData("|", "2", "a|b", "b")]
    public void Fields(string separator, string fields, string line, string expected) =>
        Assert.Equal(expected, Parts(ByFields(fields, separator), line));

    [Fact]
    public void Problems()
    {
        Assert.Null(LineParts.Problem(new SearchQuery { Columns = "x", Fields = "x", FieldSeparator = "" }));
        Assert.Null(LineParts.Create(new SearchQuery()));
        Assert.Contains("'x' is not valid", LineParts.Problem(ByColumns("x")));
        Assert.Contains("'x' is not valid", LineParts.Problem(ByFields("x")));
        Assert.Contains("separator", LineParts.Problem(ByFields("1", "")));
        Assert.Contains("separator", LineParts.Problem(ByFields("1", "::")));
        SearchQuery both = ByFields("1");
        both.OnlyInColumns = true;
        Assert.Contains("can't be used together", LineParts.Problem(both));
        Assert.Contains(LineParts.Problem(both)!, FileFilter.StartProblems(both));
    }

    [Fact]
    public void Hits_OnlyInField_PositionInWholeLine()
    {
        SearchQuery query = ByFields("2-3");
        query.SearchString = "10";

        Assert.Equal([new Hit(3, 2), new Hit(7, 2)], LineMatcher.Create(query).Find("10;10;x10;10"));
        Assert.Empty(LineMatcher.Create(query).Find("10"));
    }

    [Fact]
    public void OtherOptions_ApplyToTheField()
    {
        SearchQuery whole = ByFields("2");
        (whole.SearchString, whole.MatchWholeLine) = ("berlin", true);
        SearchQuery regex = ByFields("2");
        (regex.SearchString, regex.RegularExpression) = ("^B|n$|^$", true);
        SearchQuery word = ByColumns("3-4");
        (word.SearchString, word.WholeWordsOnly) = ("cd", true);

        Assert.Equal([new Hit(3, 6)], LineMatcher.Create(whole).Find("x;\"Berlin\";y"));
        Assert.Empty(LineMatcher.Create(whole).Find("x;Berlin West;y"));
        Assert.Equal([new Hit(2, 1), new Hit(7, 1)], LineMatcher.Create(regex).Find("x;Berlin;y"));
        Assert.Equal([new Hit(2, 0)], LineMatcher.Create(regex).Find("x;;y"));
        Assert.Equal([new Hit(2, 2)], LineMatcher.Create(word).Find("abcdef"));
    }

    [Theory]
    [InlineData("f;af;f;x", "2", "~f;~a[f]~;f;x~")]
    [InlineData("f;af;f;f", "1,4", "[f]~;af;f;~[f]")]
    [InlineData("a  f ;  f", "2", "~a  f ;~  [f]")]
    [InlineData("x;\"f\"", "2", "~x;&quot;~[f]~&quot;~")]
    public void Shown_RestOfTheLineIsNotSearched(string line, string fields, string expected)
    {
        SearchQuery query = ByFields(fields);
        query.SearchString = "f";
        LineMatch match = new(1, line, LineMatcher.Create(query).Find(line));
        FileResult file = new(@"d:\a.csv", [match]);
        SearchResult result = new(query, [file], 1, 1, match.Hits.Count, TimeSpan.Zero, false, []);
        ResultViewOptions view = new() { ShowLineNumbers = false };

        Assert.Contains($"<div class=\"Line\">{Html(expected)}</div>", ResultPageHtml.MatchingLines(result, view, "", "white"));
        Assert.Contains(Html(expected), ResultPrintHtml.Page(result, view, DateTime.Now));
        Assert.Contains(Html(expected), FileViewHtml.Page(new FileContent(file.Path, [match], null), "", "white", parts: LineParts.ForDisplay(query)));
        view.ShowWhitespace = false;
        Assert.Contains(Html(expected.Replace("  ", " ")), ResultPageHtml.MatchingLines(result, view, "", "white"));
    }

    [Fact]
    public void Shown_WholeLinesSearchedOrLineCut_NothingGrey()
    {
        SearchQuery query = ByFields("2");
        LineMatch cut = LongLines.Cut(new LineMatch(1, "a;" + new string('x', 5000) + "f", [new Hit(5002, 1)]));
        ResultPageHtml.ShownLine shown = new(1, cut.Text, cut, false);

        Assert.DoesNotContain("NotSearched", ResultPageHtml.LineHtml(shown, new ResultViewOptions(), LineParts.Create(query)));
        Assert.DoesNotContain("NotSearched", ResultPageHtml.MarkHits(new LineMatch(1, "a;f", [new Hit(2, 1)])));
        Assert.Null(LineParts.ForDisplay(ByFields("x")));
    }

    [Fact]
    public void Search_Replace_FileView_UseTheField()
    {
        string folder = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            string file = Path.Combine(folder, "a.csv");
            File.WriteAllText(file, "10;5\r\n5;10\r\n10\r\n");
            SearchQuery query = ByFields("2");
            (query.SearchString, query.FileNames, query.FolderName) = ("10", "*.csv", folder);

            SearchResult result = SearchEngine.Run(query, null, CancellationToken.None);
            Assert.Equal([2], result.Files.Single().Lines.Select(line => line.LineNumber));
            Assert.Equal(1, FileContent.Load(file, query).HitCount);

            query.NonMatchingLines = true;
            Assert.Equal([1, 3], SearchEngine.Run(query, null, CancellationToken.None).Files.Single().Lines.Select(line => line.LineNumber));
            query.NonMatchingLines = false;

            (query.ReplaceString, query.ReplaceOriginalFile, query.CreateBackup) = ("7", true, false);
            Replacer.ReplaceAll(result.Files, query, null, CancellationToken.None);
            Assert.Equal("10;5\r\n5;7\r\n10\r\n", File.ReadAllText(file));

            query.Fields = "x";
            SearchResult invalid = SearchEngine.Run(query, null, CancellationToken.None);
            Assert.Empty(invalid.Files);
            Assert.StartsWith("\"Only in fields\"", Assert.Single(invalid.Problems));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>"~text~" = not searched, "[f]" = hit.</summary>
    private static string Html(string text) => System.Text.RegularExpressions.Regex.Replace(text, "~([^~]*)~", "<span class=\"NotSearched\">$1</span>")
        .Replace("[f]", "<span class=\"Token\">f</span>");

    private static SearchQuery ByColumns(string columns) => new() { OnlyInColumns = true, Columns = columns };

    private static SearchQuery ByFields(string fields, string separator = ";") =>
        new() { OnlyInFields = true, Fields = fields, FieldSeparator = separator };

    private static string Parts(SearchQuery query, string line) => string.Join('|', LineParts.Create(query)!.Of(line)
        .Select(part => part.Length == 0 ? "<empty>" : line.Substring(part.Start, part.Length)));
}
