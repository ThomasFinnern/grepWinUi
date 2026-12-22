using GrepWinUi.Core.Search;
using SaveAndLoad;

namespace GrepWinUi.Core.Tests;

/// <summary>Style sheets of the result panes: user file → defaults file → built-in text.</summary>
public sealed class ResultCssTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "GrepWinUi.Core.Tests", Guid.NewGuid().ToString("N"));
    private readonly StorageFolders _folders;

    public ResultCssTests()
    {
        _folders = new StorageFolders(Path.Combine(_root, "user"), Path.Combine(_root, "defaults"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Load_NoFiles_BuiltIn()
    {
        CssText css = ResultCss.Load(_folders, ResultCss.FileListFileName);

        Assert.Equal(ResultCss.FileList, css.Text);
        Assert.Equal(LoadSource.NewObject, css.Source);
        Assert.Null(css.Problem);
    }

    [Fact]
    public void Load_DefaultsFileOnly_DefaultsFile()
    {
        Write(_folders.DefaultsFolder, ResultCss.MatchingLinesFileName, ".a {}");

        CssText css = ResultCss.Load(_folders, ResultCss.MatchingLinesFileName);

        Assert.Equal(".a {}", css.Text);
        Assert.Equal(LoadSource.DefaultsFile, css.Source);
    }

    [Fact]
    public void Load_UserFile_WinsOverDefaultsFile()
    {
        Write(_folders.DefaultsFolder, ResultCss.FileListFileName, ".defaults {}");
        Write(_folders.UserFolder, ResultCss.FileListFileName, ".user {}");

        CssText css = ResultCss.Load(_folders, ResultCss.FileListFileName);

        Assert.Equal(".user {}", css.Text);
        Assert.Equal(LoadSource.UserFile, css.Source);
    }

    [Fact]
    public void Load_UserFileLocked_DefaultsFileWithProblem()
    {
        Write(_folders.DefaultsFolder, ResultCss.FileListFileName, ".defaults {}");
        string userFile = Write(_folders.UserFolder, ResultCss.FileListFileName, ".user {}");

        CssText css;
        using (new FileStream(userFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            css = ResultCss.Load(_folders, ResultCss.FileListFileName);
        }

        Assert.Equal(".defaults {}", css.Text);
        Assert.Equal(LoadSource.DefaultsFile, css.Source);
        Assert.Contains(userFile, css.Problem);
    }

    [Fact]
    public void BuiltIn_KnownNamesAndUnknownEmpty()
    {
        Assert.Equal(ResultCss.FileList, ResultCss.BuiltIn(ResultCss.FileListFileName));
        Assert.Equal(ResultCss.MatchingLines, ResultCss.BuiltIn(ResultCss.MatchingLinesFileName));
        Assert.Equal("", ResultCss.BuiltIn("Other.css"));
    }

    [Theory]
    [InlineData(ResultCss.FileListFileName)]
    [InlineData(ResultCss.MatchingLinesFileName)]
    [InlineData(ResultCss.FileViewFileName)]
    public void BuiltIn_BodyHasWhiteBackground(string fileName)
    {
        string css = Normalize(ResultCss.BuiltIn(fileName));
        int start = css.IndexOf("body {", StringComparison.Ordinal);
        string body = css[start..css.IndexOf('}', start)];

        Assert.Contains("background-color: #FFFFFF;", body);
    }

    [Fact]
    public void BuiltIn_UsesClassesOfThePages()
    {
        Assert.Contains(".HeaderFoundFiles", ResultCss.FileList);
        Assert.Contains(".NotFound", ResultCss.FileList);
        Assert.Contains(".Problem", ResultCss.FileList);
        Assert.DoesNotContain("text-align: right", ResultCss.FileList);
        Assert.Contains("td.FileName div", ResultCss.FileList);
        Assert.Contains(".HeaderFoundToken", ResultCss.MatchingLines);
        Assert.Contains(".FileNameTitle", ResultCss.MatchingLines);
        Assert.Contains(".LineNumber", ResultCss.MatchingLines);
        Assert.Contains(".Token", ResultCss.MatchingLines);
    }

    [Theory]
    [InlineData(ResultCss.FileListFileName)]
    [InlineData(ResultCss.MatchingLinesFileName)]
    [InlineData(ResultCss.FileViewFileName)]
    public void DefaultsFile_EqualsBuiltIn(string fileName)
    {
        string defaultsFile = Path.Combine(AppContext.BaseDirectory, "Defaults", fileName);

        Assert.Equal(Normalize(ResultCss.BuiltIn(fileName)), Normalize(File.ReadAllText(defaultsFile)));
    }

    [Fact]
    public void Standard_DefaultsFileElseBuiltIn_UserFileIgnored()
    {
        Write(_folders.UserFolder, ResultCss.FileListFileName, ".user {}");
        Assert.Equal(ResultCss.FileList, ResultCss.Standard(_folders, ResultCss.FileListFileName));

        Write(_folders.DefaultsFolder, ResultCss.FileListFileName, ".defaults {}");
        Assert.Equal(".defaults {}", ResultCss.Standard(_folders, ResultCss.FileListFileName));
    }

    [Fact]
    public void SaveUser_WritesUserCopyThatLoadUses()
    {
        bool written = ResultCss.SaveUser(_folders, ResultCss.MatchingLinesFileName, ".mine { color: red; }");

        Assert.True(written);
        CssText css = ResultCss.Load(_folders, ResultCss.MatchingLinesFileName);
        Assert.Equal(".mine { color: red; }", css.Text);
        Assert.Equal(LoadSource.UserFile, css.Source);
        Assert.False(File.Exists(Path.Combine(_folders.UserFolder, ResultCss.MatchingLinesFileName + ".tmp")));
    }

    [Fact]
    public void SaveUser_StandardText_RemovesUserCopy()
    {
        Write(_folders.DefaultsFolder, ResultCss.FileListFileName, ".a {}\n.b {}");
        string userFile = Write(_folders.UserFolder, ResultCss.FileListFileName, ".user {}");

        bool written = ResultCss.SaveUser(_folders, ResultCss.FileListFileName, ".a {}\r\n.b {}");

        Assert.False(written);
        Assert.False(File.Exists(userFile));
        Assert.Equal(LoadSource.DefaultsFile, ResultCss.Load(_folders, ResultCss.FileListFileName).Source);
    }

    [Fact]
    public void SaveUser_StandardTextWithoutUserCopy_WritesNothing()
    {
        Assert.False(ResultCss.SaveUser(_folders, ResultCss.FileListFileName, ResultCss.FileList));
        Assert.False(File.Exists(Path.Combine(_folders.UserFolder, ResultCss.FileListFileName)));
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n").Trim();

    private static string Write(string folder, string fileName, string text)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, fileName);
        File.WriteAllText(path, text);
        return path;
    }
}
