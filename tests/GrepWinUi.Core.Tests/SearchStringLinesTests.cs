using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Several search strings, one per line ↔ one search string.</summary>
public sealed class SearchStringLinesTests
{
    [Fact]
    public void Combine_PlainLines_EscapedLongestFirst()
    {
        Assert.Equal((@"FIXME now|foo\(bar\)|TODO", true), Plain("TODO", "FIXME now", "", "foo(bar)", "TODO").Combine());
    }

    [Fact]
    public void Combine_OneOrNoLine()
    {
        Assert.Equal(("foo(bar)", false), Plain("foo(bar)", " ").Combine());
        Assert.Equal((@"a\d", true), new SearchStringLines([@"a\d"], AreRegex: true).Combine());
        Assert.Equal(("", false), Plain().Combine());
    }

    [Fact]
    public void Combine_RegexLines_KeptInOrder()
    {
        Assert.Equal((@"a\d|long.*x", true), new SearchStringLines([@"a\d", "long.*x"], AreRegex: true).Combine());
    }

    [Theory]
    [InlineData("TODO|FIXME", new[] { "TODO", "FIXME" })]
    [InlineData(@"foo\(bar\)|a b|c\|d|x\\", new[] { "foo(bar)", "a b", "c|d", @"x\" })]
    [InlineData("foo", new[] { "foo" })]
    public void Split_ListOfPlainText(string pattern, string[] expected)
    {
        SearchStringLines lines = SearchStringLines.Split(pattern, regularExpression: true);

        Assert.Equal(expected, lines.Lines);
        Assert.False(lines.AreRegex);
    }

    [Theory]
    [InlineData(@"\d+|foo", new[] { @"\d+", "foo" })]
    [InlineData("(a|b)c|d", new[] { "(a|b)c", "d" })]
    [InlineData("[|]x|[]|]|[^]|]", new[] { "[|]x", "[]|]", "[^]|]" })]
    [InlineData("a.|", new[] { "a.|" })]
    [InlineData("foo|", new[] { "foo|" })]
    public void Split_RegularExpressions(string pattern, string[] expected)
    {
        SearchStringLines lines = SearchStringLines.Split(pattern, regularExpression: true);

        Assert.Equal(expected, lines.Lines);
        Assert.True(lines.AreRegex);
        Assert.Equal((pattern, true), lines.Combine());
    }

    [Fact]
    public void Split_PlainTextAndEmpty()
    {
        Assert.Equal(["a|b"], SearchStringLines.Split("a|b", regularExpression: false).Lines);
        Assert.Empty(SearchStringLines.Split("", regularExpression: true).Lines);
    }

    [Fact]
    public void CombineThenSplit_SameStrings()
    {
        string[] strings = [@"c:\dir\*.*", "a|b", "$x = [1]", "{y}", "^top", "C# + .NET?"];

        (string pattern, bool regex) = Plain(strings).Combine();
        SearchStringLines again = SearchStringLines.Split(pattern, regex);

        Assert.Equal(strings.Order(), again.Lines.Order());
        Assert.False(again.AreRegex);
        LineMatcher matcher = LineMatcher.RegularExpression(pattern, matchCase: true);
        Assert.All(strings, text => Assert.Equal([new Hit(2, text.Length)], matcher.Find("> " + text + " <")));
    }

    [Fact]
    public void Combine_LongerStringIsTheHit_AlsoWithWholeWords()
    {
        (string pattern, _) = Plain("foo", "foobar").Combine();

        Assert.Equal([new Hit(0, 6), new Hit(7, 3)], LineMatcher.RegularExpression(pattern).Find("foobar foo"));
        Assert.Equal([new Hit(5, 3)], LineMatcher.RegularExpression(pattern, wholeWords: true).Find("foox foo"));
    }

    [Fact]
    public void Problem_NamesTheInvalidLine()
    {
        Assert.StartsWith("'(b'", new SearchStringLines(["a", "(b"], AreRegex: true).Problem());
        Assert.Null(new SearchStringLines(["a", ""], AreRegex: true).Problem());
        Assert.Null(Plain("(b").Problem());
    }

    private static SearchStringLines Plain(params string[] lines) => new(lines, AreRegex: false);
}
