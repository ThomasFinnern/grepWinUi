using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Text of groups in the replace string, and the preview of the replace dialog.</summary>
public sealed class ReplacementTests
{
    [Theory]
    [InlineData(@"foo\((\d+)\)", "bar[$1]", "x foo(12) foo(7)", "x bar[12] bar[7]")]
    [InlineData(@"(?<key>\w+)=(\w+)", "$1=${key}", "a=b", "b=a")]
    [InlineData(@"(\d)", "${1}0", "5", "50")]
    [InlineData(@"\w+", "<$0>", "ab cd", "<ab> <cd>")]
    [InlineData("a(x)?b", "[$1]", "ab axb", "[] [x]")]
    // Look-around needs the whole line, not only the hit.
    [InlineData(@"(?<=id=)(\d+)(?=;)", "<$1>", "id=5; id=6", "id=<5>; id=6")]
    // Only marks are special: PHP names, unknown groups and single dollars stay.
    [InlineData("(foo)", "$name $2 ${other} $ {1} $", "foo", "$name $2 ${other} $ {1} $")]
    [InlineData("(foo)", "$$1 costs 5$$", "foo", "$1 costs 5$")]
    // The text of a group is not looked at again.
    [InlineData("(.+)", "$1", "$1$$", "$1$$")]
    public void InLine_Groups(string search, string replace, string line, string expected) =>
        Assert.Equal(expected, InLine(new SearchQuery { SearchString = search, RegularExpression = true }, replace, line));

    [Fact]
    public void InLine_PlainSearch_IsLiteral() =>
        Assert.Equal("$1 $$ $0", InLine(new SearchQuery { SearchString = "foo" }, "$1 $$ $0", "foo"));

    [Fact]
    public void InLine_OnlyInFields_GroupsOfThatField()
    {
        SearchQuery query = new() { SearchString = "^(.)(.*)$", RegularExpression = true, OnlyInFields = true, Fields = "2", FieldSeparator = ";" };

        Assert.Equal("ab;d-c;ef", InLine(query, "$2-$1", "ab;cd;ef"));
    }

    [Fact]
    public void InLine_HitsNotFoundAgain_Null()
    {
        SearchQuery query = new() { SearchString = "(foo)", RegularExpression = true };

        Assert.Null(new Replacement("$1", query).InLine(new LineMatch(1, "foo", [new Hit(1, 2)])));
        Assert.Equal("fX", new Replacement("X", query).InLine(new LineMatch(1, "foo", [new Hit(1, 2)])));
    }

    [Fact]
    public void Preview_FirstLineWithHits()
    {
        SearchQuery query = new() { SearchString = @"foo\((\d+)\)", RegularExpression = true };

        Assert.Equal(new ReplacePreview("int a = foo(12);", "int a = bar[12];"), ReplacePreview.Of(Result(query, "\t int a = foo(12);"), "bar[$1]"));
        string far = new string('x', 50) + "foo(1) end";
        Assert.Equal(new ReplacePreview("…" + new string('x', 20) + "foo(1) end", "…" + new string('x', 20) + "1 end"),
            ReplacePreview.Of(Result(query, far), "$1"));
        Assert.Equal("", ReplacePreview.Of(Result(query, "nothing"), "x").Before);
    }

    [Fact]
    public void Preview_HitInLeadingBlanksAndInvalidExpression()
    {
        SearchQuery blanks = new() { SearchString = @"^\s+", RegularExpression = true };
        Assert.Equal(new ReplacePreview("   a", "a"), ReplacePreview.Of(Result(blanks, "   a"), ""));

        SearchResult broken = Result(blanks, "   a") with { Query = new SearchQuery { SearchString = "(", RegularExpression = true } };
        Assert.StartsWith("No preview: ", ReplacePreview.Of(broken, "$1").After);
    }

    private static LineMatch Line(SearchQuery query, string text) => new(1, text, LineMatcher.Create(query).Find(text));

    private static string? InLine(SearchQuery query, string replace, string text) =>
        new Replacement(replace, query).InLine(Line(query, text));

    private static SearchResult Result(SearchQuery query, string text) =>
        new(query, [new FileResult("a.cs", [Line(query, text)])], 1, 1, 1, TimeSpan.Zero, false, []);
}
