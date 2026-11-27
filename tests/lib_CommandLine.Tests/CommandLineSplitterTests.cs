namespace CommandLine.Tests;

public sealed class CommandLineSplitterTests
{
    [Theory]
    [InlineData("a b  c", new[] { "a", "b", "c" })]
    [InlineData(@"/Folders=""c:\my files"" Search", new[] { @"/Folders=c:\my files", "Search" })]
    [InlineData(@"""a b"" """"", new[] { "a b", "" })]
    [InlineData(@"say\""hi\"" c:\dir\", new[] { @"say""hi""", @"c:\dir\" })]
    [InlineData(@"""c:\dir\\"" next", new[] { @"c:\dir\", "next" })]
    [InlineData("   ", new string[0])]
    public void Split_WindowsRules(string line, string[] expected)
    {
        Assert.Equal(expected, CommandLineSplitter.Split(line));
    }

    [Fact]
    public void CommandFile_SkipsEmptyAndCommentLines()
    {
        string text = "/SearchString=\"token\"\r\n\r\n// ShowResult\n  /FileSpecification=\"*.cs\" Search  \n";

        IReadOnlyList<IReadOnlyList<string>> lines = CommandFile.Lines(text);

        Assert.Equal(2, lines.Count);
        Assert.Equal(["/SearchString=token"], lines[0]);
        Assert.Equal(["/FileSpecification=*.cs", "Search"], lines[1]);
    }

    [Fact]
    public void SplitThenParse_WorksTogether()
    {
        CommandLineResult<TestItems> result = CommandLineParser.Parse<TestItems>(
            CommandLineSplitter.Split(@"/SearchString=""two words"" /Folders=""c:\my files"" Search c:\a.json"));

        Assert.Equal("two words", result.Options.SearchString);
        Assert.Equal(@"c:\my files", result.Options.FolderName);
        Assert.Equal([new CommandCall("Search", null)], result.Commands);
        Assert.Equal([@"c:\a.json"], result.Files);
    }
}
