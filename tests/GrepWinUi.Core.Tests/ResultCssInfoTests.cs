using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Fixed info of the Settings pages "… CSS": selectors, meaning, standard values.</summary>
public sealed class ResultCssInfoTests
{
    /// <summary>Selectors described without a rule in the standard style sheet (columns only named).</summary>
    private static readonly string[] WithoutStandardRule = [".FileName", ".Folder", ".Matches", ".Size", ".Modified"];

    [Fact]
    public void Rules_CommentsListsAndMerge()
    {
        IReadOnlyDictionary<string, string> rules = ResultCssInfo.Rules("""
            /* .Ignored { color: red; } */
            .A,
            .B   td { color:  green;
                font-weight: bold; }
            .A { margin: 0; }
            """);

        Assert.Equal("color: green; font-weight: bold; margin: 0;", rules[".A"]);
        Assert.Equal("color: green; font-weight: bold;", rules[".B td"]);
        Assert.False(rules.ContainsKey(".Ignored"));
    }

    [Theory]
    [InlineData(ResultCss.FileListFileName)]
    [InlineData(ResultCss.MatchingLinesFileName)]
    [InlineData(ResultCss.FileViewFileName)]
    public void EverySelector_HasStandardRule(string fileName)
    {
        IReadOnlyDictionary<string, string> rules = ResultCssInfo.Rules(ResultCss.BuiltIn(fileName));

        Assert.All(ResultCssInfo.For(fileName).Where(info => !WithoutStandardRule.Contains(info.Selector)),
            info => Assert.True(rules.ContainsKey(info.Selector), $"no standard rule for '{info.Selector}'"));
    }

    [Fact]
    public void Info_DescribesExactlyTheClassesOfTheFileListPage()
    {
        HashSet<string> used = [.. ClassesIn(ResultPageHtml.FileList(Result(), "", "white")),
            .. ClassesIn(ResultPageHtml.FileList(Result() with { Files = [] }, "", "white")), "highlight"];
        HashSet<string> described = [.. ResultCssInfo.FileList.SelectMany(info => ClassesIn(info.Selector))];

        Assert.Equal(used.Order(), described.Order());
    }

    [Fact]
    public void Info_DescribesExactlyTheClassesOfTheMatchingLinesPage()
    {
        SearchResult result = Result();
        result = result with { Query = new SearchQuery { SearchString = "foo", OnlyInColumns = true, Columns = "1-3" } };
        ResultViewOptions view = new() { ShowLinesBefore = 1, ShowLinesAfter = 1, FixedFont = true };
        HashSet<string> used = [.. ClassesIn(ResultPageHtml.MatchingLines(result, view, "", "white")),
            .. ClassesIn(ResultPageHtml.MatchingLines(result with { Files = [] }, view, "", "white")),
            .. ClassesIn(ResultPageHtml.MatchingLines(result with { Files = [.. Enumerable.Repeat(result.Files[0], ResultPageHtml.MaxLines)] }, view, "", "white")), "Current"];
        HashSet<string> described = [.. ResultCssInfo.MatchingLines.SelectMany(info => ClassesIn(info.Selector))];

        Assert.Equal(used.Order(), described.Order());
    }

    [Fact]
    public void Info_DescribesExactlyTheClassesOfTheFileViewPage()
    {
        FileContent content = new("a.cs", [new LineMatch(1, "foo bar", [new Hit(0, 3)])], "A problem");
        LineParts? parts = LineParts.Create(new SearchQuery { OnlyInColumns = true, Columns = "1-3" });
        HashSet<string> used = [.. ClassesIn(FileViewHtml.Page(content, "", "white", parts: parts)), "Current"];
        HashSet<string> described = [.. ResultCssInfo.FileView.SelectMany(info => ClassesIn(info.Selector))];

        Assert.Equal(used.Order(), described.Order());
        Assert.Contains("CSS selectors of the file view (FileView.css)", ResultCssInfo.Text(ResultCss.FileViewFileName, ""));
    }

    [Fact]
    public void Text_StandardValuesFromGivenStyleSheet()
    {
        string text = ResultCssInfo.Text(ResultCss.MatchingLinesFileName, ".Token { color: purple; }");

        Assert.Contains("CSS selectors of the matching lines pane (MatchingLines.css)", text);
        Assert.Contains(".Token   (span)\r\n    A hit of the search string.\r\n    standard: color: purple;".ReplaceLineEndings(), text);
        Assert.Contains(".Gap   (div)", text);
        Assert.Contains("standard: (no standard rule)", text);
    }

    /// <summary>Class names in class="…" attributes of a page, or in a selector (".Name").</summary>
    private static IEnumerable<string> ClassesIn(string htmlOrSelector) =>
        htmlOrSelector.Contains("class=\"")
            ? Regex.Matches(htmlOrSelector, "class=\"([^\"]+)\"").SelectMany(match => match.Groups[1].Value.Split(' '))
            : Regex.Matches(htmlOrSelector, @"\.([A-Za-z]+)").Select(match => match.Groups[1].Value);

    private static SearchResult Result() => new(
        new SearchQuery { SearchString = "foo" },
        [new FileResult(@"c:\a.cs", [new LineMatch(5, "foo", [new Hit(0, 3)]), new LineMatch(20, "foo bar", [new Hit(0, 3)])],
            [new ContextLine(4, "before"), new ContextLine(21, "after")])],
        1, 1, 2, TimeSpan.Zero, false, ["A problem"]);
}
