using System.Text;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>File view: whole file with hits, its page and the position (previous / next hit and file).</summary>
public sealed class FileViewTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));

    public FileViewTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Load_AllLinesWithHits()
    {
        FileContent content = FileContent.Load(Write("one\nfoo and Foo\n\nend foo"), Query("foo"));

        Assert.Null(content.Problem);
        Assert.Equal(["one", "foo and Foo", "", "end foo"], content.Lines.Select(line => line.Text));
        Assert.Equal([1, 2, 3, 4], content.Lines.Select(line => line.LineNumber));
        Assert.Equal([new Hit(0, 3), new Hit(8, 3)], content.Lines[1].Hits);
        Assert.Equal(3, content.HitCount);
    }

    [Fact]
    public void Load_UsesSearchStringOptions()
    {
        SearchQuery query = new() { SearchString = "f(o+)", RegularExpression = true, MatchCase = true };

        FileContent content = FileContent.Load(Write("Foo fooo"), query);

        Assert.Equal([new Hit(4, 4)], content.Lines[0].Hits);
    }

    [Fact]
    public void Load_FirstMatchOnly_StillMarksAllHits()
    {
        FileContent content = FileContent.Load(Write("foo\nfoo"), new SearchQuery { SearchString = "foo", FirstMatchPerFileOnly = true });

        Assert.Equal(2, content.HitCount);
    }

    [Fact]
    public void Load_ModesWithoutHits_NothingMarked()
    {
        string path = Write("foo\nbar");

        Assert.Equal(0, FileContent.Load(path, new SearchQuery { SearchString = "foo", NonMatchingLines = true }).HitCount);
        Assert.Equal(0, FileContent.Load(path, new SearchQuery { SearchString = "foo", ListFilesWithoutMatch = true }).HitCount);
        Assert.Equal(2, FileContent.Load(path, new SearchQuery { SearchString = "", ListFilesWithoutMatch = true }).Lines.Count);
    }

    [Fact]
    public void Load_Utf16_ReadWithOwnEncoding()
    {
        string path = Path.Combine(_root, "utf16.txt");
        File.WriteAllText(path, "Größe foo", Encoding.Unicode);

        FileContent content = FileContent.Load(path, Query("größe"));

        Assert.Equal("Größe foo", content.Lines[0].Text);
        Assert.Equal(1, content.HitCount);
    }

    [Fact]
    public void Load_MissingFile_Problem()
    {
        FileContent content = FileContent.Load(Path.Combine(_root, "missing.txt"), Query("foo"));

        Assert.StartsWith("File not readable", content.Problem);
        Assert.Empty(content.Lines);
    }

    [Fact]
    public void Load_InvalidRegex_TextWithProblem()
    {
        FileContent content = FileContent.Load(Write("foo"), new SearchQuery { SearchString = "(", RegularExpression = true });

        Assert.StartsWith("Invalid regular expression", content.Problem);
        Assert.Equal("foo", Assert.Single(content.Lines).Text);
    }

    [Fact]
    public void Load_TooManyLines_CutWithProblem()
    {
        FileContent content = FileContent.Load(Write("foo\nfoo\nfoo"), Query("foo"), maxLines: 2);

        Assert.Equal(2, content.Lines.Count);
        Assert.Contains("only its first 2 lines", content.Problem);
    }

    [Fact]
    public void Load_TooManyCharacters_LineCut_HitsInsideKept()
    {
        FileContent content = FileContent.Load(Write("ab\nfoo foo"), Query("foo"), maxCharacters: 7);

        Assert.Equal("foo f", content.Lines[1].Text);
        Assert.Equal([new Hit(0, 3)], content.Lines[1].Hits);
        Assert.Contains("cut in line 2", content.Problem);
    }

    [Fact]
    public void Load_Cancelled_Throws()
    {
        Assert.Throws<OperationCanceledException>(() => FileContent.Load(Write("foo"), Query("foo"), new CancellationToken(canceled: true)));
    }

    [Fact]
    public void Page_LinesHitsAndStartHit()
    {
        FileContent content = new("a.cs", [new LineMatch(1, "<b>", []), new LineMatch(2, "x foo", [new Hit(2, 3)])], "A note");

        string html = FileViewHtml.Page(content, ".Token { color: red; }", "white", currentHit: 4);

        Assert.Contains("""<p class="Problem">A note</p>""", html);
        Assert.Contains("""<div class="Line"><span class="LineNumber">000001: </span>&lt;b&gt;</div>""", html);
        Assert.Contains("""<div class="Line"><span class="LineNumber">000002: </span>x <span class="Token">foo</span></div>""", html);
        Assert.Contains(".Token { color: red; }", html);
        Assert.Contains("showHit(4);\n</script>", html);
    }

    [Fact]
    public void StepHit_GoesOnIntoOtherFiles()
    {
        FileViewPosition last = new(0, 2, Hit: 1, HitCount: 2);
        FileViewPosition next = last.StepHit(1).WithHits(3);

        Assert.Equal(new FileViewPosition(1, 2, 0, 3), next);
        Assert.Equal(last, next.StepHit(-1).WithHits(2));
        Assert.Equal(last with { Hit = 0 }, last.StepHit(-1));
        FileViewPosition end = next with { Hit = 2 };
        Assert.False(end.CanStepOn);
        Assert.Equal(end, end.StepHit(1));
        FileViewPosition start = last with { Hit = 0 };
        Assert.False(start.CanStepBack);
        Assert.Equal(start, start.StepHit(-1));
        Assert.Equal(0, next.StepHit(-1).WithHits(0).Hit);
    }

    [Fact]
    public void Position_Hits()
    {
        FileViewPosition first = new(1, 3, 0, 2);
        FileViewPosition last = first.MoveHit(1);

        Assert.False(first.HasPreviousHit);
        Assert.True(first.HasNextHit);
        Assert.Equal(1, last.Hit);
        Assert.True(last.HasPreviousHit);
        Assert.False(last.HasNextHit);
        Assert.Equal(last, last.MoveHit(1));
        Assert.Equal("Hit 2 / 2     File 2 / 3", last.Text);
    }

    [Fact]
    public void Position_Files()
    {
        FileViewPosition middle = new(1, 3, 5, 9);

        Assert.True(middle.HasPreviousFile);
        Assert.True(middle.HasNextFile);
        Assert.Equal(new FileViewPosition(2, 3), middle.MoveFile(1));
        Assert.False(middle.MoveFile(1).HasNextFile);
        Assert.False(middle.MoveFile(-1).HasPreviousFile);
        Assert.Equal("No hits     File 3 / 3", middle.MoveFile(1).Text);
        Assert.False(new FileViewPosition(0, 1).HasNextHit);
    }

    private static SearchQuery Query(string text) => new() { SearchString = text };

    private string Write(string text)
    {
        string path = Path.Combine(_root, "file.txt");
        File.WriteAllText(path, text);
        return path;
    }
}
