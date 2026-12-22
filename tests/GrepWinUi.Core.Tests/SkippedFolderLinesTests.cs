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
    public void Split_Words()
    {
        Assert.Equal(["bin", "obj"], SkippedFolderLines.Split(" bin  obj ").Lines);
        Assert.Empty(SkippedFolderLines.Split("").Lines);
        Assert.Equal((string.Join(' ', SkippedFolderLines.CommonNames), false), new SkippedFolderLines(SkippedFolderLines.CommonNames).Combine());
    }
}
