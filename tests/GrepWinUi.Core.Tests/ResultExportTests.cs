using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>File → Save search result as ... (temp folders only).</summary>
public sealed class ResultExportTests : IDisposable
{
    private readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"))).FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData(ResultExportKind.Text, "foo", "foo.txt")]
    [InlineData(ResultExportKind.FileListHtml, "foo", "foo_files.html")]
    [InlineData(ResultExportKind.MatchingLinesHtml, "a|b*c", "a_b_c_lines.html")]
    [InlineData(ResultExportKind.Pdf, "***", "SearchResult.pdf")]
    [InlineData(ResultExportKind.Text, "", "SearchResult.txt")]
    [InlineData(ResultExportKind.Text, "1234567890123456789012345678901234567890xyz", "1234567890123456789012345678901234567890.txt")]
    public void SuggestedName_FromSearchString(ResultExportKind kind, string searchString, string expected) =>
        Assert.Equal(expected, ResultExport.SuggestedName(kind, searchString));

    [Theory]
    [InlineData(ResultExportKind.Text, @"d:\a.b\todo", @"d:\a.b\todo.txt")]
    [InlineData(ResultExportKind.Text, "todo.md", "todo.md")]
    [InlineData(ResultExportKind.FileListHtml, "todo", "todo.html")]
    [InlineData(ResultExportKind.MatchingLinesHtml, "todo.htm", "todo.htm")]
    [InlineData(ResultExportKind.Pdf, "todo", "todo.pdf")]
    public void WithExtension_AddedOnlyWhenThereIsNone(ResultExportKind kind, string path, string expected) =>
        Assert.Equal(expected, ResultExport.WithExtension(kind, path));

    [Fact]
    public void WriteText_AsShown()
    {
        ResultViewOptions view = new() { ShowLinesBefore = 1 };

        Assert.Equal("""
            Lines with 'foo'
            SUMMARY
            A problem

            d:\a.cs
            000001- before
            000002: 	int  foo = foo;
            --
            000009: <foo>

            d:\b.cs
            000003: foo


            """, Text(view), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void WriteText_ViewOptions()
    {
        string hitsOnly = Text(new ResultViewOptions { ShowWholeLine = false, ShowLineNumbers = false, ShowFileNames = false });
        Assert.Contains("\nfoo … foo\nfoo\n\nfoo\n", hitsOnly.ReplaceLineEndings("\n"));
        Assert.DoesNotContain(@"d:\a.cs", hitsOnly);

        Assert.Contains("000002:  int foo = foo;", Text(new ResultViewOptions { ShowWhitespace = false }));
        Assert.EndsWith("\n\nd:\\a.cs\nd:\\b.cs\n", Text(new ResultViewOptions { ShowFileContents = false, ShowFileNames = false }).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void WriteText_AllLines()
    {
        LineMatch[] lines = [.. Enumerable.Range(1, ResultPageHtml.MaxLines + 5).Select(number => new LineMatch(number, "foo", [new Hit(0, 3)]))];
        using StringWriter writer = new();

        ResultExport.WriteText(writer, Result() with { Files = [new FileResult("a", lines)] }, new ResultViewOptions());

        Assert.Contains(ResultPageHtml.LineNumber(lines.Length) + ": foo", writer.ToString());
    }

    [Fact]
    public void FileListPage_WithoutScript()
    {
        Assert.DoesNotContain("<script>", ResultPageHtml.FileList(Result(), "", "white", withScript: false));
        Assert.Contains("a.cs", ResultPageHtml.FileList(Result(), "", "white", withScript: false));
    }

    [Fact]
    public async Task WriteFile_CompleteOrOldFileStays()
    {
        string path = Path.Combine(_root, "x.txt");
        File.WriteAllText(path, "old");

        await Assert.ThrowsAsync<IOException>(() => ResultExport.WriteFileAsync(path, async temporary =>
        {
            await File.WriteAllTextAsync(temporary, "half");
            throw new IOException("disk full");
        }));
        Assert.Equal("old", File.ReadAllText(path));

        await ResultExport.WriteFileAsync(path, temporary => File.WriteAllTextAsync(temporary, "new"));
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(_root));
    }

    private static string Text(ResultViewOptions view)
    {
        SearchResult result = Result();
        using StringWriter writer = new();
        ResultExport.WriteText(writer, result, view);
        return writer.ToString().Replace(ResultPageHtml.Summary(result), "SUMMARY");
    }

    private static SearchResult Result() => new(
        new SearchQuery { SearchString = "foo" },
        [
            new FileResult(@"d:\a.cs", [new LineMatch(2, "\tint  foo = foo;", [new Hit(6, 3), new Hit(12, 3)]), new LineMatch(9, "<foo>", [new Hit(1, 3)])],
                [new ContextLine(1, "before")]),
            new FileResult(@"d:\b.cs", [new LineMatch(3, "foo", [new Hit(0, 3)])]),
        ],
        2, 1, 4, TimeSpan.Zero, false, ["A problem"]);
}
