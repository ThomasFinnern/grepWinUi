using System.Text;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Replace in the files of a search result (temp folders only).</summary>
public sealed class ReplacerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));

    public ReplacerTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            foreach (string file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void ReplaceOriginal_WithBackup_ChangesHitsOnlyKeepsOriginalAsBackup()
    {
        string path = WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo = 1;\nbar foo foo\nnothing\n"));
        SearchQuery query = Query("foo", replace: "baz");

        ReplaceReport report = Replacer.ReplaceAll(Search(query).Files, query, null, CancellationToken.None);

        Assert.Equal("baz = 1;\nbar baz baz\nnothing\n", File.ReadAllText(path));
        Assert.Equal("foo = 1;\nbar foo foo\nnothing\n", File.ReadAllText(path + Replacer.BackupExtension));
        Assert.Equal(1, report.FilesChanged);
        Assert.Equal(3, report.HitsReplaced);
        Assert.Empty(report.Problems);
        Assert.False(report.Cancelled);
        Assert.False(File.Exists(path + ".grepWinUi.tmp"));
    }

    [Fact]
    public void WithoutBackup_NoBackupFile()
    {
        string path = WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo"));
        SearchQuery query = Query("foo", replace: "x");
        query.CreateBackup = false;

        Replacer.ReplaceAll(Search(query).Files, query, null, CancellationToken.None);

        Assert.Equal("x", File.ReadAllText(path));
        Assert.False(File.Exists(path + Replacer.BackupExtension));
    }

    [Fact]
    public void NotOriginal_WritesNewFileOriginalUnchanged()
    {
        string path = WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo"));
        SearchQuery query = Query("foo", replace: "x");
        query.ReplaceOriginalFile = false;

        FileReplaceOutcome outcome = Replacer.ReplaceAll(Search(query).Files, query, null, CancellationToken.None).Files[0];

        Assert.Equal("foo", File.ReadAllText(path));
        Assert.Equal(At("a.New.cs"), outcome.WrittenFile);
        Assert.Equal("x", File.ReadAllText(At("a.New.cs")));
        Assert.Null(outcome.BackupFile);
        Assert.False(File.Exists(path + Replacer.BackupExtension));
    }

    [Theory]
    [InlineData("utf-8 bom")]
    [InlineData("utf-8")]
    [InlineData("utf-16 le bom")]
    [InlineData("utf-16 be bom")]
    [InlineData("ansi")]
    public void KeepsEncodingBomAndLineEnds(string kind)
    {
        Encoding encoding = kind switch
        {
            "utf-8 bom" => new UTF8Encoding(true),
            "utf-8" => new UTF8Encoding(false),
            "utf-16 le bom" => Encoding.Unicode,
            "utf-16 be bom" => Encoding.BigEndianUnicode,
            _ => FileKind.Ansi,
        };
        string original = "größe foo\r\nzwei\rfoo drei\nende";
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(original)];
        string path = WriteBytes("e.txt", bytes);
        SearchQuery query = Query("foo", replace: "bär");

        Replacer.ReplaceAll(Search(query).Files, query, null, CancellationToken.None);

        byte[] expected = [.. encoding.GetPreamble(), .. encoding.GetBytes("größe bär\r\nzwei\rbär drei\nende")];
        Assert.Equal(expected, File.ReadAllBytes(path));
    }

    [Fact]
    public void FileChangedSinceSearch_SkippedUnchanged()
    {
        string path = WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo\n"));
        SearchQuery query = Query("foo", replace: "x");
        SearchResult result = Search(query);
        File.WriteAllText(path, "inserted\nfoo\n");

        FileReplaceOutcome outcome = Replacer.ReplaceAll(result.Files, query, null, CancellationToken.None).Files[0];

        Assert.Contains("differs from the search result", outcome.Problem);
        Assert.Null(outcome.WrittenFile);
        Assert.Equal("inserted\nfoo\n", File.ReadAllText(path));
        Assert.False(File.Exists(path + Replacer.BackupExtension));
    }

    [Fact]
    public void LongLineCutInResult_Skipped()
    {
        string path = WriteBytes("long.txt", Encoding.UTF8.GetBytes("foo" + new string('x', LongLines.MaxLength + 10)));
        SearchQuery query = Query("foo", replace: "x");

        FileReplaceOutcome outcome = Replacer.ReplaceInFile(Search(query).Files[0], query);

        Assert.NotNull(outcome.Problem);
        Assert.StartsWith("foo", File.ReadAllText(path));
    }

    [Fact]
    public void BinaryFile_Skipped()
    {
        string path = WriteBytes("b.bin", [.. Encoding.ASCII.GetBytes("foo"), 0, 1, 2]);
        SearchQuery query = Query("foo", replace: "x");

        FileReplaceOutcome outcome = Replacer.ReplaceInFile(Search(query).Files[0], query);

        Assert.Contains("binary", outcome.Problem);
        Assert.Equal((byte)'f', File.ReadAllBytes(path)[0]);
    }

    [Fact]
    public void ReadOnlyFile_ProblemUnchanged()
    {
        string path = WriteBytes("r.txt", Encoding.UTF8.GetBytes("foo"));
        File.SetAttributes(path, FileAttributes.ReadOnly);
        SearchQuery query = Query("foo", replace: "x");
        query.CreateBackup = false;

        FileReplaceOutcome outcome = Replacer.ReplaceInFile(Search(query).Files[0], query);

        Assert.NotNull(outcome.Problem);
        Assert.Equal("foo", File.ReadAllText(path));
        Assert.False(File.Exists(path + ".grepWinUi.tmp"));
    }

    [Fact]
    public void BackupFolder_SameNamesGetNumbers()
    {
        WriteBytes(@"one\a.cs", Encoding.UTF8.GetBytes("foo"));
        WriteBytes(@"two\a.cs", Encoding.UTF8.GetBytes("foo foo"));
        SearchQuery query = Query("foo", replace: "x");
        query.UseBackupFolder = true;
        query.BackupFolder = At("backup");

        ReplaceReport report = Replacer.ReplaceAll(Search(query).Files, query, null, CancellationToken.None);

        Assert.Equal([At(@"backup\a.cs.bk!"), At(@"backup\a.cs.2.bk!")], report.Files.Select(file => file.BackupFile));
        Assert.Equal("foo", File.ReadAllText(At(@"backup\a.cs.bk!")));
        Assert.Equal("foo foo", File.ReadAllText(At(@"backup\a.cs.2.bk!")));
    }

    [Fact]
    public void Confirm_NoSkipsCancelStops()
    {
        WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo"));
        WriteBytes("b.cs", Encoding.UTF8.GetBytes("foo"));
        WriteBytes("c.cs", Encoding.UTF8.GetBytes("foo"));
        SearchQuery query = Query("foo", replace: "x");
        query.ConfirmEachFile = true;
        Queue<ReplaceAnswer> answers = new([ReplaceAnswer.Yes, ReplaceAnswer.No, ReplaceAnswer.Cancel]);

        ReplaceReport report = Replacer.ReplaceAll(Search(query).Files, query, _ => answers.Dequeue(), CancellationToken.None);

        Assert.True(report.Cancelled);
        Assert.Equal(2, report.Files.Count);
        Assert.True(report.Files[1].Skipped);
        Assert.Equal("x", File.ReadAllText(At("a.cs")));
        Assert.Equal("foo", File.ReadAllText(At("b.cs")));
        Assert.Equal("foo", File.ReadAllText(At("c.cs")));
    }

    [Fact]
    public void CancelToken_StopsBeforeFirstFile()
    {
        WriteBytes("a.cs", Encoding.UTF8.GetBytes("foo"));
        SearchQuery query = Query("foo", replace: "x");
        using CancellationTokenSource cancel = new();
        cancel.Cancel();

        ReplaceReport report = Replacer.ReplaceAll(Search(query).Files, query, null, cancel.Token);

        Assert.True(report.Cancelled);
        Assert.Empty(report.Files);
        Assert.Equal("foo", File.ReadAllText(At("a.cs")));
    }

    [Fact]
    public void RegexSearch_TextOfGroups_QueryOfTheSearchCounts()
    {
        string path = WriteBytes("a.cs", Encoding.UTF8.GetBytes("id=12 id=7"));
        SearchQuery query = Query(@"id=(\d+)", replace: "n=$1");
        query.RegularExpression = true;

        // The window's query was edited after the search: the groups come from the one that found the hits.
        SearchQuery edited = query.Copy();
        edited.SearchString = "(x)";

        ReplaceReport report = Replacer.ReplaceAll(Search(query).Files, edited, null, CancellationToken.None, searched: query);

        Assert.Empty(report.Problems);
        Assert.Equal("n=12 n=7", File.ReadAllText(path));
    }

    [Fact]
    public void ReplaceInLine_AllHitsInOrder()
    {
        LineMatch line = new(1, "a foo b FOO c", [new Hit(8, 3), new Hit(2, 3)]);

        Assert.Equal("a X b X c", Replacer.ReplaceInLine(line, _ => "X"));
        Assert.Equal("a  b  c", Replacer.ReplaceInLine(line, _ => ""));
    }

    [Fact]
    public void SplitLines_LikeReadLine()
    {
        Assert.Equal([("a", "\r\n"), ("b", "\n"), ("c", "\r"), ("", "\r"), ("d", "")], Replacer.SplitLines("a\r\nb\nc\r\rd"));
        Assert.Equal([("c", "\r\n"), ("", "\n")], Replacer.SplitLines("c\r\n\n"));
        Assert.Equal([("a", "\n")], Replacer.SplitLines("a\n"));
        Assert.Empty(Replacer.SplitLines(""));
    }

    [Theory]
    [InlineData(nameof(SearchQuery.NonMatchingLines))]
    [InlineData(nameof(SearchQuery.ListFilesWithoutMatch))]
    [InlineData(nameof(SearchQuery.FileNamesOnly))]
    public void CannotReplace_ModesWithoutHits(string option)
    {
        SearchQuery query = Query("foo", "x");
        typeof(SearchQuery).GetProperty(option)!.SetValue(query, true);

        Assert.NotNull(Replacer.CannotReplaceReason(query));
        Assert.Null(Replacer.CannotReplaceReason(Query("foo", "x")));
    }

    [Fact]
    public void Paths()
    {
        Assert.Equal(@"c:\src\a.New.cs", Replacer.NewFilePath(@"c:\src\a.cs"));
        HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(@"c:\src\a.cs.bk!", Replacer.BackupPath(@"c:\src\a.cs", new SearchQuery(), used));
        Assert.Equal(@"c:\src\a.txt.bk!", Replacer.BackupPath(@"c:\src\a.txt", new SearchQuery(), used));
    }

    private SearchQuery Query(string search, string replace) =>
        new() { SearchString = search, ReplaceString = replace, FolderName = _root, FileNames = "*.*" };

    private static SearchResult Search(SearchQuery query) => SearchEngine.Run(query, null, CancellationToken.None);

    private string At(string relative) => Path.Combine(_root, relative);

    private string WriteBytes(string relative, byte[] bytes)
    {
        string path = At(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
