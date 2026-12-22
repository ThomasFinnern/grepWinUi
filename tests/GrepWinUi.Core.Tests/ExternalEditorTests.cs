using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>External editor: which one is used and its arguments.</summary>
public sealed class ExternalEditorTests
{
    [Theory]
    [InlineData("Notepad++", "-n12 \"c:\\my src\\a.cs\"")]
    [InlineData("VS Code", "-g \"c:\\my src\\a.cs:12\"")]
    [InlineData("Notepad", "\"c:\\my src\\a.cs\"")]
    public void ArgumentsFor_StandardEditors(string name, string expected)
    {
        Assert.All(ExternalEditor.Standard.Where(editor => editor.Name == name),
            editor => Assert.Equal(expected, editor.ArgumentsFor(@"c:\my src\a.cs", 12)));
    }

    [Fact]
    public void ArgumentsFor_PlaceholderInPath_Kept()
    {
        ExternalEditor editor = new("X", "x.exe", "{line} \"{file}\"");

        Assert.Equal("3 \"c:\\{line}.txt\"", editor.ArgumentsFor(@"c:\{line}.txt", 3));
    }

    [Fact]
    public void FirstExisting_PreferredElseLast()
    {
        Assert.Equal("Notepad++", ExternalEditor.FirstExisting(ExternalEditor.Standard, _ => true).Name);
        Assert.Equal("VS Code", ExternalEditor.FirstExisting(ExternalEditor.Standard, path => path.EndsWith("Code.exe")).Name);
        Assert.Equal("Notepad", ExternalEditor.FirstExisting(ExternalEditor.Standard, _ => false).Name);
    }

    [Fact]
    public void ProgramPath_VariablesReplaced()
    {
        Assert.True(File.Exists(ExternalEditor.Standard[^1].ProgramPath));
    }

    [Fact]
    public void LineOfHit_LineOfEachHit()
    {
        FileContent content = new("a.cs",
            [new LineMatch(1, "x", []), new LineMatch(2, "foo foo", [new Hit(0, 3), new Hit(4, 3)]), new LineMatch(3, "foo", [new Hit(0, 3)])], null);

        Assert.Equal([2, 2, 3], new[] { 0, 1, 2 }.Select(content.LineOfHit));
        Assert.Equal(1, content.LineOfHit(3));
        Assert.Equal(1, new FileContent("a.cs", [], null).LineOfHit(0));
    }
}
