using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;
using SaveAndLoad;

namespace GrepWinUi.Core.Tests;

/// <summary>Texts and lists of Search → Replace (confirmation, question per file, report, status bar).</summary>
public sealed class ReplaceTextTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void CloseQuestion_NamesTheSearch() => Assert.StartsWith("Replacing 'foo' is still running.", ReplaceText.CloseQuestion("foo"));

    [Fact]
    public void Confirmation_CountsAndBackupNextToFiles()
    {
        string text = ReplaceText.Confirmation(new SearchQuery { ReplaceString = "bar" }, Result());

        Assert.Contains("Replace 'foo' by 'bar'", text);
        Assert.Contains("at 3 hits in 2 files", text);
        Assert.Contains("backups \"name.ext.bk!\" go next to them", text);
        Assert.DoesNotContain("asked again", text);
    }

    [Fact]
    public void Confirmation_Variants()
    {
        Assert.Contains("No backup is made!", ReplaceText.Confirmation(new SearchQuery { CreateBackup = false }, Result()));
        Assert.Contains("new files \"name.New.ext\"", ReplaceText.Confirmation(new SearchQuery { ReplaceOriginalFile = false }, Result()));
        Assert.Contains(@"go to 'd:\bak'", ReplaceText.Confirmation(new SearchQuery { UseBackupFolder = true, BackupFolder = @" d:\bak " }, Result()));
        Assert.Contains("asked again before each file", ReplaceText.Confirmation(new SearchQuery { ConfirmEachFile = true }, Result()));
    }

    [Fact]
    public void FileQuestion_HitsAndPath()
    {
        string text = ReplaceText.FileQuestion(Result().Files[0]);

        Assert.StartsWith("Replace 2 hits in\n" + @"c:\src\a.cs ?", text);
    }

    [Fact]
    public void Report_CountsSkippedCancelledProblemsAndHint()
    {
        List<FileReplaceOutcome> files =
        [
            new(@"c:\a.cs", 2, @"c:\a.cs", @"c:\a.cs.bk!", null),
            new(@"c:\b.cs", 0, null, null, null, Skipped: true),
            .. Enumerable.Range(1, 12).Select(i => new FileReplaceOutcome($@"c:\p{i}.cs", 0, null, null, $"Not replaced in 'p{i}'")),
        ];

        string text = ReplaceText.Report(new ReplaceReport(files, Cancelled: true), totalFiles: 20);

        Assert.Contains("Replaced 2 hits in 1 of 20 files.", text);
        Assert.Contains("Skipped by you: 1 files.", text);
        Assert.Contains("Cancelled: 6 files were not handled.", text);
        Assert.Contains("Not changed (12):", text);
        Assert.Contains("Not replaced in 'p10'", text);
        Assert.DoesNotContain("Not replaced in 'p11'", text);
        Assert.Contains("… and 2 more.", text);
        Assert.Contains("Restart search (Alt+R)", text);
    }

    [Fact]
    public void Status_RunningAndDone()
    {
        IReadOnlyList<FileResult> files = Result().Files;

        SearchStatus running = ReplaceText.Running("foo", 1, files, TimeSpan.FromSeconds(3));
        Assert.Equal(new SearchStatus("Replacing 'foo'", @"c:\src\b.cs", "src", "1 / 2", "00:00:03", IsRunning: true, Percent: 50), running);

        ReplaceReport report = new([new(@"c:\src\a.cs", 2, @"c:\src\a.cs", null, null), new(@"c:\src\b.cs", 0, null, null, "x")], false);
        SearchStatus done = ReplaceText.Done(report, 2, TimeSpan.FromSeconds(4));
        Assert.Equal(new SearchStatus("Replace done", "Replaced 2 hits in 1 files, 1 files not changed", "", "2 / 2", "00:00:04", IsRunning: false), done);
        Assert.Equal("Replace cancelled", ReplaceText.Done(report with { Cancelled = true }, 2, TimeSpan.Zero).Title);
    }

    [Fact]
    public void Lists_RememberReplaceAndSaveLoad()
    {
        ObjectStore store = new(new StorageFolders(Path.Combine(_root, "user"), Path.Combine(_root, "defaults")));
        SearchLists lists = new();
        lists.RememberReplace(new SearchQuery { ReplaceString = "bar", UseBackupFolder = false, BackupFolder = @"d:\ignored" });
        lists.RememberReplace(new SearchQuery { ReplaceString = "", UseBackupFolder = true, BackupFolder = @" d:\bak " });

        lists.Save(store);
        SearchLists loaded = SearchLists.Load(store, out IReadOnlyList<string> problems);

        Assert.Empty(problems);
        Assert.Equal(["bar"], loaded.ReplaceStrings.Items);
        Assert.Equal([@"d:\bak"], loaded.BackupFolders.Items);
    }

    private static SearchResult Result() => new(
        new SearchQuery { SearchString = "foo" },
        [
            new FileResult(@"c:\src\a.cs", [new LineMatch(1, "foo foo", [new Hit(0, 3), new Hit(4, 3)])]),
            new FileResult(@"c:\src\b.cs", [new LineMatch(5, "foo", [new Hit(0, 3)])]),
        ],
        2, 1, 3, TimeSpan.Zero, false, []);
}
