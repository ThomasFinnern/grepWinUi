using System.IO.Compression;
using System.Text;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>"Search inside ZIP archives": a ZIP file is searched like a folder (temp folders only).</summary>
public sealed class ZipSearchTests : IDisposable
{
    private static readonly DateTime Old = new(2020, 3, 4, 10, 20, 30);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));

    public ZipSearchTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "sub"));
        File.WriteAllText(Path.Combine(_root, "a.cs"), "foo outside");
        Zip("b.zip", ("main.cs", "one\nfoo in zip"), ("src/deep/x.cs", "foo\nfoo"), ("src/bin/y.cs", "foo"), ("readme.md", "foo"), ("empty/", ""));
        Zip(@"sub\c.ZIP", ("c.cs", "foo"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void OptionOff_ArchivesAreNotOpened()
    {
        SearchQuery query = Query();
        query.SearchInsideZipArchives = false;

        Assert.Equal(["a.cs"], Found(query));
    }

    [Fact]
    public void FileNames_ApplyInside_ArchiveNeedsNoPattern()
    {
        SearchResult result = Run(Query());

        Assert.Equal(["a.cs", @"b.zip\main.cs", @"b.zip\src\bin\y.cs", @"b.zip\src\deep\x.cs", @"sub\c.ZIP\c.cs"], Names(result));
        Assert.Empty(result.Problems);
        Assert.Equal(6, result.MatchCount);
        Assert.Equal(2, result.Files[1].Lines[0].LineNumber);
        Assert.Equal(14, result.Files[1].Size);
        Assert.Equal(Old, result.Files[1].Modified);
    }

    [Fact]
    public void Filters_ApplyInside()
    {
        SearchQuery skipFolders = Query();
        (skipFolders.SkipFolders, skipFolders.SkippedFolders) = (true, "bin");
        SearchQuery skipByName = Query();
        (skipByName.SkipFolders, skipByName.SkipFoldersAsRegex, skipByName.SkippedFolders) = (true, true, "^bin$");
        SearchQuery skipByPath = Query();
        (skipByPath.SkipFolders, skipByPath.SkipFoldersAsRegex, skipByPath.SkippedFolders) = (true, true, @"^b\.zip\\src$");
        SearchQuery skipZip = Query();
        (skipZip.SkipByExtension, skipZip.SkippedExtensions) = (true, "zip");
        SearchQuery baseName = Query();
        (baseName.BaseNameAsRegex, baseName.BaseNamePattern) = (true, "^deep$");
        SearchQuery folderRegex = Query();
        (folderRegex.FolderNamesAsRegex, folderRegex.FolderNamePattern, folderRegex.RegularExpressionOn) = (true, @"^b\.zip\\src", RegexTarget.PathName);
        SearchQuery date = Query();
        (date.FilterByFileDate, date.ModifiedWithinLast, date.ModifiedWithinValue, date.ModifiedWithinUnit) = (true, true, 1, TimeUnit.Days);
        SearchQuery topOnly = Query();
        topOnly.IncludeSubfolders = false;
        SearchQuery depth = Query();
        (depth.LimitFolderDepth, depth.MaxFolderDepth) = (true, 1);

        Assert.Equal(["a.cs", @"b.zip\main.cs", @"b.zip\src\deep\x.cs", @"sub\c.ZIP\c.cs"], Found(skipFolders));
        Assert.Equal(Found(skipFolders), Found(skipByName));
        Assert.Equal(["a.cs", @"b.zip\main.cs", @"sub\c.ZIP\c.cs"], Found(skipByPath));
        Assert.Equal(["a.cs"], Found(skipZip));
        Assert.Equal([@"b.zip\src\deep\x.cs"], Found(baseName));
        Assert.Equal([@"b.zip\src\bin\y.cs", @"b.zip\src\deep\x.cs"], Found(folderRegex));
        Assert.Equal(["a.cs"], Found(date));
        Assert.Equal(["a.cs", @"b.zip\main.cs", @"b.zip\src\bin\y.cs", @"b.zip\src\deep\x.cs"], Found(topOnly));
        // All folders inside a ZIP file are searched, whatever the depth.
        Assert.Equal(Found(Query()), Found(depth));
    }

    [Fact]
    public void AllFiles_ArchiveItselfAndArchiveInArchiveAreNotSearched()
    {
        Zip("d.zip", ("inner.zip", "foo"), ("FOO.txt", "foo"), ("foo.txt", "foo"), ("../out.txt", "foo"));
        SearchQuery query = Query();
        query.FileNames = "*.*";
        query.CountFilesFirst = true;

        // FOO.txt and foo.txt are two files in an archive.
        Assert.Equal([@"d.zip\FOO.txt", @"d.zip\foo.txt"], Found(query).Where(name => name.StartsWith("d.zip")).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("b.zip", Found(query));
    }

    [Fact]
    public void DamagedAndPasswordArchives_AreProblems_SearchContinues()
    {
        File.WriteAllText(Path.Combine(_root, "aa.zip"), "foo, no archive");
        Zip("ab.zip", ("secret.cs", "foo"), ("secret2.cs", "foo"));
        MarkEncrypted(Path.Combine(_root, "ab.zip"));

        SearchResult result = Run(Query());

        Assert.Equal(5, result.Files.Count);
        Assert.Equal(2, result.Problems.Count);
        Assert.Contains("ZIP file not readable", result.Problems[0]);
        Assert.Contains("aa.zip", result.Problems[0]);
        Assert.Contains("2 files", result.Problems[1]);
        Assert.Contains("password", result.Problems[1]);
    }

    [Fact]
    public void NamesWithUmlautsAndTextEncodings()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using (ZipArchive zip = new(File.Create(Path.Combine(_root, "u.zip")), ZipArchiveMode.Create))
        {
            using Stream stream = zip.CreateEntry("Größe.cs").Open();
            stream.Write(Encoding.Unicode.GetPreamble());
            stream.Write(Encoding.Unicode.GetBytes("foo Ä"));
        }

        FileResult file = Assert.Single(Run(Query()).Files, file => file.Path.Contains("u.zip"));

        Assert.EndsWith(@"u.zip\Größe.cs", file.Path);
        Assert.Equal("foo Ä", file.Lines[0].Text);
    }

    [Fact]
    public void OnlyInFilesOfResult_ReadsFilesInside()
    {
        string inside = Path.Combine(_root, @"b.zip\src\deep\x.cs");
        string missing = Path.Combine(_root, @"b.zip\gone.cs");

        SearchResult result = SearchEngine.Run(Query(), null, CancellationToken.None, default, [inside, missing]);

        Assert.Equal([@"b.zip\src\deep\x.cs"], Names(result));
        Assert.Equal([$"File not found: '{missing}'"], result.Problems);
    }

    [Fact]
    public void FileView_ShowsFileInside()
    {
        FileContent content = FileContent.Load(Path.Combine(_root, @"b.zip\main.cs"), Query());

        Assert.Null(content.Problem);
        Assert.Equal(["one", "foo in zip"], content.Lines.Select(line => line.Text));
        Assert.Equal(1, content.HitCount);
        Assert.StartsWith("File not readable", FileContent.Load(Path.Combine(_root, @"b.zip\gone.cs"), Query()).Problem);
    }

    [Fact]
    public void Replace_LeavesArchivesUnchanged_NoQuestion()
    {
        SearchResult result = Run(Query());
        string archive = Path.Combine(_root, "b.zip");
        byte[] before = File.ReadAllBytes(archive);
        SearchQuery options = result.Query.Copy();
        (options.ReplaceString, options.ConfirmEachFile, options.ReplaceOriginalFile, options.CreateBackup) = ("bar", true, true, false);
        List<string> asked = [];

        ReplaceReport report = Replacer.ReplaceAll(result.Files, options, file => { asked.Add(file.Path); return ReplaceAnswer.Yes; }, CancellationToken.None);

        Assert.Equal([Path.Combine(_root, "a.cs")], asked);
        Assert.Equal(1, report.FilesChanged);
        Assert.Equal(4, report.Problems.Count());
        Assert.All(report.Problems, problem => Assert.Contains("inside a ZIP file", problem));
        Assert.Equal(before, File.ReadAllBytes(archive));
        string confirmation = ReplaceText.Confirmation(options, result);
        Assert.Contains("at 1 hits in 1 files", confirmation);
        Assert.Contains("4 files inside ZIP files are not changed", confirmation);
    }

    [Fact]
    public void Split_OnlyBelowAnExistingFile()
    {
        string archive = Path.Combine(_root, "b.zip");
        Directory.CreateDirectory(Path.Combine(_root, "folder.zip"));

        Assert.Equal((archive, @"src\a.cs"), ZipFiles.Split(archive + @"\src\a.cs"));
        Assert.Null(ZipFiles.Split(archive));
        Assert.False(ZipFiles.IsInside(Path.Combine(_root, @"folder.zip\a.cs")));
    }

    private SearchQuery Query() => new() { SearchString = "foo", FileNames = "*.cs", FolderName = _root, IncludeSubfolders = true, SearchInsideZipArchives = true };

    private static SearchResult Run(SearchQuery query) => SearchEngine.Run(query, null, CancellationToken.None);

    private List<string> Found(SearchQuery query) => Names(Run(query));

    private List<string> Names(SearchResult result) => [.. result.Files.Select(file => Path.GetRelativePath(_root, file.Path))];

    private void Zip(string name, params (string Name, string Text)[] entries)
    {
        using ZipArchive zip = new(File.Create(Path.Combine(_root, name)), ZipArchiveMode.Create);
        foreach ((string entryName, string text) in entries)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName);
            entry.LastWriteTime = new DateTimeOffset(Old);
            using StreamWriter writer = new(entry.Open());
            writer.Write(text);
        }
    }

    /// <summary>Sets the "encrypted" flag of all entries (local and central headers).</summary>
    private static void MarkEncrypted(string archive)
    {
        byte[] bytes = File.ReadAllBytes(archive);
        for (int index = 0; index + 10 < bytes.Length; index++)
        {
            if (bytes[index] == 'P' && bytes[index + 1] == 'K' && (bytes[index + 2], bytes[index + 3]) is (1, 2) or (3, 4))
            {
                bytes[index + (bytes[index + 2] == 1 ? 8 : 6)] |= 1;
            }
        }
        File.WriteAllBytes(archive, bytes);
    }
}
