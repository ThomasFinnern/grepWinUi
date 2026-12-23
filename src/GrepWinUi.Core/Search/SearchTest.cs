using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.Search;

/// <summary>A hit in the sample text.</summary>
/// <param name="Line">Line number, from 1.</param>
/// <param name="Start">Position in the whole text, from 0.</param>
/// <param name="Text">The found text; empty for a hit of length 0.</param>
/// <param name="Groups">Text of each group <c>( )</c>; null when the group took no part in the hit.</param>
public sealed record SearchTestHit(int Line, int Start, string Text, IReadOnlyList<string?> Groups);

/// <summary>Result of a test.</summary>
/// <param name="Hits">Hits in text order, at most <see cref="SearchTest.MaxHits"/>.</param>
/// <param name="GroupNames">Column titles of the groups: "Group 1" or the name of a named group.</param>
/// <param name="LineCount">Lines of the sample text.</param>
/// <param name="Problem">What is wrong with the search string, or null.</param>
/// <param name="IsCut">True when there are more hits than shown.</param>
public sealed record SearchTestResult(
    IReadOnlyList<SearchTestHit> Hits, IReadOnlyList<string> GroupNames, int LineCount, string? Problem = null, bool IsCut = false)
{
    /// <summary>E.g. "2 hits in 1 of 2 lines".</summary>
    public string Summary()
    {
        int lines = Hits.Select(hit => hit.Line).Distinct().Count();
        string hits = IsCut ? $"The first {Hits.Count:N0} hits" : Hits.Count == 1 ? "1 hit" : $"{Hits.Count:N0} hits";
        return $"{hits} in {lines:N0} of {(LineCount == 1 ? "1 line" : $"{LineCount:N0} lines")}";
    }
}

/// <summary>
/// Tools → Test search string: searches a sample text line by line with the program's own <see cref="LineMatcher"/>, so the
/// hits are those of a real search.
/// </summary>
public static class SearchTest
{
    /// <summary>Hits shown at most; the test stops there.</summary>
    public const int MaxHits = 1000;

    /// <summary>Search string of the example: finds the functions in the example text.</summary>
    public const string ExampleSearchString = "P.*function";

    /// <summary>
    /// What the window starts with: the active search and the kept sample text. Without a sample text (first start or
    /// cleared): the example text with its regular expression; without a search string: only the example's.
    /// </summary>
    public static (SearchQuery Query, string SampleText) Start(SearchQuery active, string keptText)
    {
        SearchQuery example = new() { SearchString = ExampleSearchString, RegularExpression = true };
        return string.IsNullOrWhiteSpace(keptText)
            ? (example, ExampleText())
            : (active.SearchString.Length == 0 ? example : QueryOf(active), keptText);
    }

    private static string ExampleText()
    {
        using Stream stream = typeof(SearchTest).Assembly.GetManifestResourceStream("SearchTestExample.txt")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }

    /// <summary>Search string and the options that decide what is a hit; everything else keeps its standard value.</summary>
    public static SearchQuery QueryOf(SearchQuery query) => CopySearchString(query, new SearchQuery());

    /// <summary>Puts the tested search string and its options into <paramref name="target"/>, the rest stays.</summary>
    /// <returns><paramref name="target"/>.</returns>
    public static SearchQuery CopySearchString(SearchQuery source, SearchQuery target)
    {
        target.SearchString = source.SearchString;
        target.RegularExpression = source.RegularExpression;
        target.MatchCase = source.MatchCase;
        target.WholeWordsOnly = source.WholeWordsOnly;
        target.MatchWholeLine = source.MatchWholeLine;
        return target;
    }

    /// <summary>
    /// Searches <paramref name="text"/>. A search string that is not valid or too slow is reported in
    /// <see cref="SearchTestResult.Problem"/>; the hits found before are kept.
    /// </summary>
    /// <exception cref="OperationCanceledException">Cancelled (checked at each line).</exception>
    public static SearchTestResult Run(SearchQuery query, string text, CancellationToken cancel = default)
    {
        string[] lines = text.Split('\n');
        if (query.SearchString.Length == 0)
        {
            return new([], [], lines.Length);
        }
        LineMatcher matcher;
        try
        {
            matcher = LineMatcher.Create(QueryOf(query));
        }
        catch (ArgumentException ex)
        {
            return new([], [], lines.Length, ex.Message);
        }

        List<SearchTestHit> hits = [];
        int start = 0;
        for (int index = 0; index < lines.Length; index++)
        {
            cancel.ThrowIfCancellationRequested();
            string line = lines[index].TrimEnd('\r');
            try
            {
                foreach (GroupedHit found in matcher.FindWithGroups(line))
                {
                    if (hits.Count == MaxHits)
                    {
                        return new(hits, matcher.GroupNames, lines.Length, IsCut: true);
                    }
                    hits.Add(new(index + 1, start + found.Hit.Start, line.Substring(found.Hit.Start, found.Hit.Length), found.Groups));
                }
            }
            catch (RegexMatchTimeoutException)
            {
                return new(hits, matcher.GroupNames, lines.Length,
                    $"Line {index + 1}: stopped, the expression takes longer than {LineMatcher.RegexTimeout.TotalSeconds:0} seconds.");
            }
            start += lines[index].Length + 1;
        }
        return new(hits, matcher.GroupNames, lines.Length);
    }
}
