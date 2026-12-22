using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>"Skip folders", one name per line.</summary>
public sealed class SkippedFolderLinesTests
{
    [Fact]
    public void Combine_NamesOnce_LastNameOfPaths()
    {
        SkippedFolderLines lines = new(["bin", "", " obj* ", "BIN", @"d:\src\.git\", "\"c:/x/node_modules\""]);

        Assert.Equal(("bin obj* .git node_modules", false), lines.Combine());
    }

    [Fact]
    public void Combine_BlankInName_SkipsTheFolder()
    {
        (string text, _) = new SkippedFolderLines(["My Files"]).Combine();
        FileFilter filter = FileFilter.Create(new SearchQuery { SkipFolders = true, SkippedFolders = text });

        Assert.Equal("My?Files", text);
        Assert.True(filter.SkipsFolder(@"c:\a\My Files"));
        Assert.False(filter.SkipsFolder(@"c:\a\Files"));
    }

    [Fact]
    public void Regex_LinesJoinedAndSplitAgain()
    {
        SkippedFolderLines lines = new([@"^\.git$", "", @"^(a|b)\\bin$", @"^\.git$"], AreRegex: true);

        Assert.Equal((@"^\.git$|^(a|b)\\bin$", true), lines.Combine());
        Assert.Equal([@"^\.git$", @"^(a|b)\\bin$"], SkippedFolderLines.Split(lines.Combine().Text, regularExpression: true).Lines);
        Assert.Null(lines.Problem());
        Assert.NotNull(new SkippedFolderLines(["("], AreRegex: true).Problem());
        Assert.Null(new SkippedFolderLines(["("]).Problem());
    }

    [Fact]
    public void LineOf_CommonName_ExactNameAsRegex()
    {
        Assert.Equal(".git", SkippedFolderLines.LineOf(".git", regularExpression: false));
        Assert.Equal(@"^\.git$", SkippedFolderLines.LineOf(".git", regularExpression: true));
    }

    [Fact]
    public void Split_Words()
    {
        Assert.Equal(["bin", "obj"], SkippedFolderLines.Split(" bin  obj ").Lines);
        Assert.Empty(SkippedFolderLines.Split("").Lines);
        Assert.Equal((string.Join(' ', SkippedFolderLines.CommonNames), false), new SkippedFolderLines(SkippedFolderLines.CommonNames).Combine());
    }
}
