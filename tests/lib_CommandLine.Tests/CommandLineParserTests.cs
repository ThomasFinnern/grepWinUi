namespace CommandLine.Tests;

/// <summary>Example items class: options and commands only.</summary>
[Command("Search", "Run the search")]
[Command("CmdFile", "Run the command lines of a file", ValueName = "file")]
public sealed class TestItems
{
    public enum Target
    {
        PathAndFileName,
        PathName,
    }

    [Option("Search text")]
    public string? SearchString { get; set; }

    [Option("Match case of the search string")]
    public bool? MatchCase { get; set; }

    [Option("Lines shown before a match")]
    public int? MatchAbove { get; set; }

    [Option("What the RegEx is matched against")]
    public Target? RegexOn { get; set; }

    [Option("Folders to search", Name = "Folders", ValueName = "folders")]
    public string? FolderName { get; set; }

    [Option("Only files modified after")]
    public DateTime? ModifiedFrom { get; set; }

    [Option("Program ends when all is done")]
    public bool CloseAfterCommandsDone { get; set; }

    /// <summary>Not an option: no attribute.</summary>
    public string NotAnOption { get; set; } = "start";
}

public sealed class CommandLineParserTests
{
    private static CommandLineResult<TestItems> Parse(params string[] args) => CommandLineParser.Parse<TestItems>(args);

    [Fact]
    public void Options_SlashDashDoubleDash_CaseIgnored()
    {
        CommandLineResult<TestItems> result = Parse("/searchstring=foo", "-MATCHCASE", "--MatchAbove=3", "/RegexOn=pathname");

        Assert.Equal("foo", result.Options.SearchString);
        Assert.True(result.Options.MatchCase);
        Assert.Equal(3, result.Options.MatchAbove);
        Assert.Equal(TestItems.Target.PathName, result.Options.RegexOn);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void NotGiven_StaysNullOrStartValue()
    {
        CommandLineResult<TestItems> result = Parse();

        Assert.Null(result.Options.SearchString);
        Assert.Null(result.Options.MatchCase);
        Assert.False(result.Options.CloseAfterCommandsDone);
        Assert.Equal("start", result.Options.NotAnOption);
        Assert.False(result.HelpRequested);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("YES", true)]
    [InlineData("on", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("no", false)]
    [InlineData("off", false)]
    [InlineData("0", false)]
    public void Bool_Values(string value, bool expected)
    {
        Assert.Equal(expected, Parse($"/MatchCase={value}").Options.MatchCase);
    }

    [Fact]
    public void Values_QuotesRemovedBlanksKeptEmptyAllowed()
    {
        Assert.Equal(@"c:\my files", Parse(@"/Folders=""c:\my files""").Options.FolderName);
        Assert.Equal("a=b", Parse("/SearchString=a=b").Options.SearchString);
        Assert.Equal("", Parse("/SearchString=").Options.SearchString);
    }

    [Fact]
    public void Date_WithAndWithoutTime_BadValueError()
    {
        Assert.Equal(new DateTime(2026, 11, 27), Parse("/ModifiedFrom=2026-11-27").Options.ModifiedFrom);
        Assert.Equal(new DateTime(2026, 11, 27, 14, 30, 0), Parse("/ModifiedFrom=2026-11-27T14:30").Options.ModifiedFrom);
        Assert.Equal(new DateTime(2026, 11, 27, 14, 30, 5), Parse("/ModifiedFrom=\"2026-11-27 14:30:05\"").Options.ModifiedFrom);
        Assert.Equal(["Option '/ModifiedFrom=27.11.2026': '27.11.2026' is not a date like 2026-11-27 or 2026-11-27T14:30."],
            Parse("/ModifiedFrom=27.11.2026").Errors);
        Assert.Contains("/ModifiedFrom=yyyy-mm-dd", CommandLineHelp.Text<TestItems>());
    }

    [Fact]
    public void HelpRows_OptionsWithParameterThenCommands()
    {
        IReadOnlyList<HelpRow> rows = CommandLineHelp.Rows<TestItems>();

        Assert.Equal(new HelpRow(HelpRowKind.Option, "/?  /h  /help", "", "Show this help"), rows[0]);
        Assert.Contains(new HelpRow(HelpRowKind.Option, "/SearchString", "=text", "Search text"), rows);
        Assert.Contains(new HelpRow(HelpRowKind.Option, "/MatchCase", "[=true|false]", "Match case of the search string"), rows);
        Assert.Contains(new HelpRow(HelpRowKind.Option, "/Folders", "=folders", "Folders to search"), rows);
        Assert.Equal(
            [new HelpRow(HelpRowKind.Command, "Search", "", "Run the search"),
             new HelpRow(HelpRowKind.Command, "CmdFile", "=file", "Run the command lines of a file")],
            rows.Where(row => row.Kind == HelpRowKind.Command));
        Assert.True(rows.TakeWhile(row => row.Kind == HelpRowKind.Option).Count() == rows.Count(row => row.Kind == HelpRowKind.Option));
    }

    [Fact]
    public void Names_AndIsGiven()
    {
        Assert.Equal(["Search", "CmdFile"], CommandLineParser.CommandNames<TestItems>());
        Assert.Contains("Folders", CommandLineParser.OptionNames<TestItems>());
        Assert.DoesNotContain("NotAnOption", CommandLineParser.OptionNames<TestItems>());

        TestItems items = Parse("/matchcase=false").Options;
        Assert.True(CommandLineParser.IsGiven(items, "MatchCase"));
        Assert.False(CommandLineParser.IsGiven(items, "SearchString"));
        Assert.False(CommandLineParser.IsGiven(items, "Unknown"));
    }

    [Fact]
    public void OptionName_FromAttribute()
    {
        CommandLineResult<TestItems> result = Parse(@"/Folders=d:\src", "/FolderName=x");

        Assert.Equal(@"d:\src", result.Options.FolderName);
        Assert.Equal(["Unknown option '/FolderName=x'."], result.Errors);
    }

    [Fact]
    public void Errors_UnknownMissingAndInvalidValues_OthersStillParsed()
    {
        CommandLineResult<TestItems> result = Parse(
            "/Unknown", "/SearchString", "/MatchAbove=x", "/MatchCase=maybe", "/RegexOn=other", "/RegexOn=1", "/NotAnOption=y", "/MatchAbove=2");

        Assert.Equal(7, result.Errors.Count);
        Assert.Contains("Unknown option '/Unknown'.", result.Errors);
        Assert.Contains("Option '/SearchString': needs a value: /SearchString=text.", result.Errors);
        Assert.Contains("Option '/MatchAbove=x': 'x' is not a whole number.", result.Errors);
        Assert.Contains("Option '/MatchCase=maybe': 'maybe' is not true / false.", result.Errors);
        Assert.Contains("Option '/RegexOn=other': 'other' is not one of PathAndFileName, PathName.", result.Errors);
        Assert.Contains("Unknown option '/NotAnOption=y'.", result.Errors);
        Assert.Equal(2, result.Options.MatchAbove);
    }

    [Fact]
    public void Commands_InOrderWithValues_CaseIgnored()
    {
        CommandLineResult<TestItems> result = Parse("search", "CmdFile=a.cmd", "/MatchCase", "Search", @"cmdfile=""b c.cmd""");

        Assert.Equal(
            [new CommandCall("Search", null), new CommandCall("CmdFile", "a.cmd"), new CommandCall("Search", null), new CommandCall("CmdFile", "b c.cmd")],
            result.Commands);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Commands_WrongValue_Errors()
    {
        CommandLineResult<TestItems> result = Parse("CmdFile", "CmdFile=", "Search=x");

        Assert.Empty(result.Commands);
        Assert.Equal(
            ["Command 'CmdFile' needs a value: CmdFile=file.", "Command 'CmdFile=' needs a value: CmdFile=file.", "Command 'Search=x' takes no value."],
            result.Errors);
    }

    [Fact]
    public void OtherWords_AreFiles_DoubleDashEndsOptions()
    {
        CommandLineResult<TestItems> result = Parse(@"c:\r\a.result.json", "-", "x=y", "--", "/MatchCase", "Search", "--");

        Assert.Equal([@"c:\r\a.result.json", "-", "x=y", "/MatchCase", "Search", "--"], result.Files);
        Assert.Null(result.Options.MatchCase);
        Assert.Empty(result.Commands);
    }

    [Theory]
    [InlineData("/?")]
    [InlineData("-h")]
    [InlineData("/HELP")]
    public void Help_Requested(string arg)
    {
        CommandLineResult<TestItems> result = Parse(arg);

        Assert.True(result.HelpRequested);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void HelpText_OptionsCommandsAligned()
    {
        string text = CommandLineHelp.Text<TestItems>();
        string[] lines = text.ReplaceLineEndings("\n").Split('\n');

        Assert.Contains("   /?  /h  /help", text);
        Assert.Contains(lines, line => line.StartsWith("   /SearchString=text ") && line.EndsWith("Search text"));
        Assert.Contains(lines, line => line.StartsWith("   /MatchCase[=true|false] "));
        Assert.Contains(lines, line => line.StartsWith("   /RegexOn=PathAndFileName|PathName "));
        Assert.Contains(lines, line => line.StartsWith("   /Folders=folders "));
        Assert.Contains(lines, line => line.StartsWith("   CmdFile=file ") && line.EndsWith("Run the command lines of a file"));
        Assert.DoesNotContain("NotAnOption", text);
        int column = lines.First(line => line.StartsWith("   /SearchString")).IndexOf("Search text", StringComparison.Ordinal);
        Assert.Equal(column, lines.First(line => line.StartsWith("   Search ")).IndexOf("Run the search", StringComparison.Ordinal));
    }
}
