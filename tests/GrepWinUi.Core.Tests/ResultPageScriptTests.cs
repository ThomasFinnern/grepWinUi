using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Click on a file in the file list → matching lines pane scrolls to that file.</summary>
public sealed class ResultPageScriptTests
{
    [Theory]
    [InlineData("""{"kind":"click","file":0}""", 0)]
    [InlineData("""{"kind":"click","file":12}""", 12)]
    [InlineData("""{"file":3,"kind":"click"}""", 3)]
    public void ParseFileClick_ClickMessage_Index(string json, int expected)
    {
        Assert.Equal(expected, ResultPageScript.ParseFileClick(json));
    }

    [Theory]
    [InlineData("""{"kind":"open","file":1}""")]
    [InlineData("""{"kind":"click","file":-1}""")]
    [InlineData("""{"kind":"click","file":1.5}""")]
    [InlineData("""{"kind":"click","file":"1"}""")]
    [InlineData("""{"kind":"click"}""")]
    [InlineData("\"click\"")]
    [InlineData("not json")]
    [InlineData("")]
    public void ParseFileClick_OtherOrBroken_Null(string json)
    {
        Assert.Null(ResultPageScript.ParseFileClick(json));
    }

    [Fact]
    public void ParseFileOpen_OnlyDoubleClickMessage()
    {
        Assert.Equal(3, ResultPageScript.ParseFileOpen("""{"kind":"open","file":3}"""));
        Assert.Null(ResultPageScript.ParseFileOpen("""{"kind":"click","file":3}"""));
        Assert.Null(ResultPageScript.ParseFileOpen("""{"kind":"open","file":-1}"""));
        Assert.Contains("'dblclick'", ResultPageScript.FileList);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("12", 12)]
    [InlineData("null", null)]
    [InlineData("-1", null)]
    [InlineData("", null)]
    public void ParseMenuFile_IndexOrNull(string json, int? expected)
    {
        Assert.Equal(expected, ResultPageScript.ParseMenuFile(json));
        Assert.Contains("'contextmenu'", ResultPageScript.FileList);
    }

    [Fact]
    public void CopyEntries_NamePathCompletePath()
    {
        Assert.Equal(["Copy file name", "Copy path", "Copy complete path"], FileCopyEntry.All.Select(entry => entry.Label));
        Assert.Equal(["a b.cs", @"c:\my src", @"c:\my src\a b.cs"], FileCopyEntry.All.Select(entry => entry.TextOf(@"c:\my src\a b.cs")));
        Assert.Equal(@"c:\", FileCopyEntry.All[1].TextOf(@"c:\a.cs"));
    }

    [Fact]
    public void FirstLineNumber_FirstFoundLineOr1()
    {
        Assert.Equal(2, Result().Files[1].FirstLineNumber());
        Assert.Equal(1, new FileResult("a.cs", []).FirstLineNumber());
    }

    [Fact]
    public void ScrollToFile_UsesFileId()
    {
        Assert.Equal("file-4", ResultPageScript.FileId(4));
        Assert.Contains("getElementById('file-4')", ResultPageScript.ScrollToFile(4));
        Assert.Contains("scrollIntoView", ResultPageScript.ScrollToFile(4));
    }

    [Fact]
    public void FileList_RowsHaveIndexAndPageHasScript()
    {
        string html = ResultPageHtml.FileList(Result(), "", "white");

        Assert.Contains("""<tr data-file="0"><td class="FileName"><div title="a.cs">""", html);
        Assert.Contains("""<tr data-file="1"><td class="FileName"><div title="b.cs">""", html);
        Assert.Contains("<script>\n" + ResultPageScript.FileList + "\n</script></body>", html);
    }

    [Fact]
    public void FileList_NoFiles_NoScript()
    {
        string html = ResultPageHtml.FileList(Result() with { Files = [] }, "", "white");

        Assert.DoesNotContain("<script>", html);
    }

    [Fact]
    public void MatchingLines_FileTitlesHaveIds()
    {
        string html = ResultPageHtml.MatchingLines(Result(), new ResultViewOptions(), "", "white");

        Assert.Contains("""<div class="FileNameTitle" id="file-0">c:\src\a.cs</div>""", html);
        Assert.Contains("""<div class="FileNameTitle" id="file-1">c:\src\b.cs</div>""", html);
    }

    [Fact]
    public void MatchingLines_FileNamesOff_EmptyAnchorPerFile()
    {
        string html = ResultPageHtml.MatchingLines(Result(), new ResultViewOptions { ShowFileNames = false }, "", "white");

        Assert.Contains("""<span id="file-0"></span>""", html);
        Assert.Contains("""<span id="file-1"></span>""", html);
        Assert.DoesNotContain("FileNameTitle", html);
    }

    [Fact]
    public void ShowMatch_HitsOrLines_ShowFileMarksTheRow()
    {
        Assert.Contains("getElementsByClassName('Token')", ResultPageScript.ShowMatch(7, lines: false));
        Assert.Contains(ResultPageScript.ScrollToMatch, ResultPageScript.ShowMatch(7, lines: false));
        Assert.Contains(ResultPageScript.ScrollToMatch, FileViewHtml.Script);
        Assert.Contains("all[7]", ResultPageScript.ShowMatch(7, lines: false));
        Assert.Contains(".Line:not(.ContextLine)", ResultPageScript.ShowMatch(7, lines: true));
        Assert.Contains("showFile(3)", ResultPageScript.ShowFile(3));
        Assert.Contains("function showFile(index)", ResultPageScript.FileList);
    }

    [Theory]
    [InlineData("""{"kind":"showAll"}""", true)]
    [InlineData("""{"kind":"click","file":1}""", false)]
    [InlineData("\"showAll\"", false)]
    [InlineData("{broken", false)]
    public void IsShowAll_OnlyTheButtonMessage(string json, bool expected) => Assert.Equal(expected, ResultPageScript.IsShowAll(json));

    [Fact]
    public void FileListCss_HasHighlightRule()
    {
        Assert.Contains("tr.highlight td {", ResultCss.FileList);
    }

    private static SearchResult Result() => new(
        new SearchQuery { SearchString = "foo", FileNames = "*.cs", FolderName = @"c:\src" },
        [
            new FileResult(@"c:\src\a.cs", [new LineMatch(1, "foo", [new Hit(0, 3)])]),
            new FileResult(@"c:\src\b.cs", [new LineMatch(2, "foo", [new Hit(0, 3)])]),
        ],
        FilesSearched: 2, FoldersSearched: 1, MatchCount: 2, Duration: TimeSpan.Zero, Cancelled: false, Problems: []);
}
