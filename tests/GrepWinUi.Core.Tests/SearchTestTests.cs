using System.Diagnostics;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Tools → Test search string.</summary>
public sealed class SearchTestTests
{
    private const string Sample = "foo(12) bar(7)\r\nnothing here\nFoo(3)";

    [Fact]
    public void Regex_HitsWithLinePositionAndGroups()
    {
        SearchTestResult result = SearchTest.Run(Regex(@"(\w+)\((?<number>\d+)\)"), Sample);

        Assert.Equal(["Group 1", "number"], result.GroupNames);
        Assert.Equal([(1, "foo(12)", "foo", "12"), (1, "bar(7)", "bar", "7"), (3, "Foo(3)", "Foo", "3")],
            result.Hits.Select(hit => (hit.Line, hit.Text, hit.Groups[0], hit.Groups[1])));
        Assert.All(result.Hits, hit => Assert.Equal(hit.Text, Sample.Substring(hit.Start, hit.Text.Length)));
        Assert.Equal("3 hits in 2 of 3 lines", result.Summary());
        Assert.Null(result.Problem);
    }

    [Fact]
    public void GroupWithoutPart_IsNull_EmptyHitStays()
    {
        SearchTestResult result = SearchTest.Run(Regex("(a)|(b)"), "b");
        Assert.Equal([null, "b"], Assert.Single(result.Hits).Groups);

        Assert.Equal((2, 2, ""), SearchTest.Run(Regex("^$"), "a\n\nb").Hits.Select(hit => (hit.Line, hit.Start, hit.Text)).Single());
    }

    [Fact]
    public void Options_AsInARealSearch()
    {
        SearchQuery query = new() { SearchString = "foo", MatchCase = true };
        Assert.Equal("1 hit in 1 of 3 lines", SearchTest.Run(query, Sample).Summary());
        Assert.Empty(SearchTest.Run(query, Sample).GroupNames);

        Assert.Empty(SearchTest.Run(new SearchQuery { SearchString = "her", WholeWordsOnly = true }, Sample).Hits);
        Assert.Equal(2, Assert.Single(SearchTest.Run(new SearchQuery { SearchString = "nothing here", MatchWholeLine = true }, Sample).Hits).Line);
        Assert.Empty(SearchTest.Run(new SearchQuery { SearchString = @"\d" }, Sample).Hits);
        // Columns belong to the files, not to the sample.
        Assert.Equal(2, SearchTest.Run(new SearchQuery { SearchString = "foo", OnlyInColumns = true, Columns = "50" }, Sample).Hits.Count);
    }

    [Fact]
    public void EmptyOrWrongSearchString()
    {
        SearchTestResult empty = SearchTest.Run(new SearchQuery(), Sample);
        Assert.Null(empty.Problem);
        Assert.Equal("0 hits in 0 of 3 lines", empty.Summary());

        Assert.NotNull(SearchTest.Run(Regex("(foo"), Sample).Problem);
    }

    [Fact]
    public void SlowExpression_IsStopped_EarlierHitsStay()
    {
        Stopwatch watch = Stopwatch.StartNew();

        SearchTestResult result = SearchTest.Run(Regex(@"(a+)+\d"), "a1\n" + new string('a', 60) + "\na1");

        Assert.StartsWith("Line 2: stopped", result.Problem);
        Assert.Single(result.Hits);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void ManyHits_AreCut()
    {
        SearchTestResult result = SearchTest.Run(Regex("a"), new string('a', SearchTest.MaxHits + 1));

        Assert.True(result.IsCut);
        Assert.Equal(SearchTest.MaxHits, result.Hits.Count);
        Assert.False(SearchTest.Run(Regex("a"), new string('a', SearchTest.MaxHits)).IsCut);
    }

    [Fact]
    public void Cancelled_Throws() =>
        Assert.Throws<OperationCanceledException>(() => { SearchTest.Run(Regex("a"), "a", new CancellationToken(canceled: true)); });

    [Theory]
    [InlineData("")]
    [InlineData(" \n")]
    public void Start_WithoutSample_ExampleWithItsRegex(string kept)
    {
        (SearchQuery query, string text) = SearchTest.Start(new SearchQuery { SearchString = "foo", MatchCase = true }, kept);

        Assert.Equal(("P.*function", true, false), (query.SearchString, query.RegularExpression, query.MatchCase));
        SearchTestResult result = SearchTest.Run(query, text);
        Assert.Equal(1, result.Hits.Count(hit => hit.Text == "public function"));
        Assert.Equal(8, result.Hits.Count(hit => hit.Text == "private function"));
    }

    [Fact]
    public void Start_WithSample_ActiveSearch()
    {
        (SearchQuery query, string text) = SearchTest.Start(new SearchQuery { SearchString = "foo", MatchCase = true }, "a foo");
        Assert.Equal(("foo", false, true, "a foo"), (query.SearchString, query.RegularExpression, query.MatchCase, text));

        (query, text) = SearchTest.Start(new SearchQuery(), "a foo");
        Assert.Equal((SearchTest.ExampleSearchString, true, "a foo"), (query.SearchString, query.RegularExpression, text));
    }

    [Fact]
    public void CopySearchString_KeepsFilesAndFolder()
    {
        SearchQuery target = SearchTest.CopySearchString(
            new SearchQuery { SearchString = "x", RegularExpression = true, MatchCase = true, WholeWordsOnly = true, MatchWholeLine = true, FileNames = "no" },
            new SearchQuery { FileNames = "*.cs", FolderName = @"d:\src", NonMatchingLines = true });

        Assert.Equal(("x", true, true, true, true), (target.SearchString, target.RegularExpression, target.MatchCase, target.WholeWordsOnly, target.MatchWholeLine));
        Assert.Equal(("*.cs", @"d:\src", true), (target.FileNames, target.FolderName, target.NonMatchingLines));
    }

    private static SearchQuery Regex(string pattern) => new() { SearchString = pattern, RegularExpression = true };
}
