using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Page for File → Print result.</summary>
public sealed class ResultPrintHtmlTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 30, 0);

    [Fact]
    public void Page_TitleDetailsFileListThenLines()
    {
        string html = Page(Result(new SearchQuery { SearchString = "<foo>", FileNames = "*.cs", FolderName = @"d:\src" }));

        int[] order = [.. new[] { "<title>Lines with &#39;&lt;foo&gt;&#39;</title>", "<h1>Lines with", @"d:\src", "Printed: " + Now.ToString("g"),
            "Folder not found", "<h2>File list</h2>", "<thead>", "a.cs", "<h2>Matching lines</h2>", "class=\"FileNameTitle\"", "<span class=\"Token\">&lt;foo&gt;</span>" }
            .Select(text => html.IndexOf(text, StringComparison.Ordinal))];
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Order(), order);
        Assert.Contains(@"<td class=""Folder"">d:\<wbr>src</td>", html);
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<foo>", html);
    }

    [Fact]
    public void Page_UsesViewOptions()
    {
        SearchResult result = Result(new SearchQuery { SearchString = "<foo>" });

        string plain = Page(result, new ResultViewOptions { ShowLineNumbers = false, FixedFont = false, ShowLinesBefore = 0 });
        string all = Page(result, new ResultViewOptions { ShowLineNumbers = true, FixedFont = true, ShowLinesBefore = 1 });

        Assert.DoesNotContain("000002: ", plain);
        Assert.DoesNotContain("the line before", plain);
        Assert.DoesNotContain("<body class", plain);
        Assert.Contains("000002: ", all);
        Assert.Contains("the line before", all);
        Assert.Contains("<body class=\"FixedFont\">", all);
    }

    [Fact]
    public void Page_WithoutLines_OnlyFileList()
    {
        string noContents = Page(Result(new SearchQuery { SearchString = "<foo>" }), new ResultViewOptions { ShowFileContents = false });
        string namesOnly = Page(Result(new SearchQuery { SearchString = "<foo>", FileNamesOnly = true }));

        Assert.Contains("<h2>File list</h2>", noContents);
        Assert.DoesNotContain("<h2>Matching lines</h2>", noContents);
        Assert.DoesNotContain("<h2>Matching lines</h2>", namesOnly);
    }

    [Fact]
    public void Page_TooManyLines_SaysSo()
    {
        LineMatch[] lines = [.. Enumerable.Range(1, ResultPageHtml.MaxLines + 1).Select(number => new LineMatch(number, "foo", [new Hit(0, 3)]))];
        SearchResult result = new(new SearchQuery { SearchString = "foo" }, [new FileResult(@"d:\a.cs", lines)], 1, 1, lines.Length, TimeSpan.Zero, false, []);

        string html = Page(result);

        Assert.Contains($"First {ResultPageHtml.MaxLines:N0} of {lines.Length:N0} lines shown.", html);
        Assert.DoesNotContain("<button", html);
    }

    private static string Page(SearchResult result, ResultViewOptions? view = null) => ResultPrintHtml.Page(result, view ?? new ResultViewOptions(), Now);

    private static SearchResult Result(SearchQuery query) => new(
        query, [new FileResult(@"d:\src\a.cs", [new LineMatch(2, "a <foo> b", [new Hit(2, 5)])], [new ContextLine(1, "the line before")])],
        1, 1, 1, TimeSpan.FromSeconds(1), Cancelled: false, ["Folder not found: 'x'"]);
}
