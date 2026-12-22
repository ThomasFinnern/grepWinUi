using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>"Skip by extension", one extension per line.</summary>
public sealed class SkippedExtensionLinesTests
{
    [Fact]
    public void Combine_SameFormOnce()
    {
        SkippedExtensionLines lines = new(["*.exe", "", ".dll", " zip ", "EXE", ".min.js pdb"]);

        Assert.Equal(("*.exe *.dll *.zip *.min.js *.pdb", false), lines.Combine());
    }

    [Fact]
    public void Split_SameForm()
    {
        Assert.Equal(["*.exe", "*.dll"], SkippedExtensionLines.Split("exe  .dll").Lines);
        Assert.Empty(SkippedExtensionLines.Split(" ").Lines);
    }

    [Fact]
    public void CommonExtensions_KeptAsWritten_AndSkipped()
    {
        (string text, _) = new SkippedExtensionLines(SkippedExtensionLines.CommonExtensions).Combine();
        FileFilter filter = FileFilter.Create(new SearchQuery { SkipByExtension = true, SkippedExtensions = text });

        Assert.Equal(string.Join(' ', SkippedExtensionLines.CommonExtensions), text);
        Assert.False(filter.Accepts("", "setup.EXE"));
        Assert.False(filter.Accepts("", "jquery.min.js"));
        Assert.True(filter.Accepts("", "main.js"));
    }
}
