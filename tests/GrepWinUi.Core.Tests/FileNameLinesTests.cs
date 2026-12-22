using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>File names, one pattern per line ↔ the "File names" input.</summary>
public sealed class FileNameLinesTests
{
    [Fact]
    public void Combine_Patterns_BlanksDuplicatesAndMissingStar()
    {
        Assert.Equal(("*.cs *.md Makefile *.gitignore", false), Wildcards("*.cs", " *.md ", "", "*.CS", "Makefile", ".gitignore").Combine());
        Assert.Equal(("*.cs *.md", false), Wildcards("*.cs .md").Combine());
        Assert.Equal(("", false), Wildcards(" ").Combine());
    }

    [Fact]
    public void Combine_BlankInFileName_FindsTheFile()
    {
        (string text, _) = Wildcards("my file*.txt").Combine();
        FileFilter filter = FileFilter.Create(new SearchQuery { FileNames = text });

        Assert.Equal("my?file*.txt", text);
        Assert.True(filter.Accepts("", "my file 1.txt"));
        Assert.False(filter.Accepts("", "file1.txt"));
    }

    [Fact]
    public void Split_Patterns()
    {
        FileNameLines lines = FileNameLines.Split("*.cs  *.md", regularExpression: false);

        Assert.Equal(["*.cs", "*.md"], lines.Lines);
        Assert.False(lines.AreRegex);
        Assert.Empty(FileNameLines.Split(" ", regularExpression: false).Lines);
    }

    [Fact]
    public void Regex_SplitAndCombine()
    {
        FileNameLines lines = FileNameLines.Split(@"\.(cs|md)$|^a b", regularExpression: true);

        Assert.Equal([@"\.(cs|md)$", "^a b"], lines.Lines);
        Assert.Equal((@"\.(cs|md)$|^a b", true), lines.Combine());
    }

    [Fact]
    public void Problem_OnlyForRegularExpressions()
    {
        Assert.StartsWith("'*.cs'", new FileNameLines(["a", "*.cs"], AreRegex: true).Problem());
        Assert.Null(Wildcards("*.cs").Problem());
    }

    private static FileNameLines Wildcards(params string[] lines) => new(lines, AreRegex: false);
}
