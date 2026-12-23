using System.Reflection;
using CommandLine;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>The program's command line items, the option table, and the start decisions.</summary>
public sealed class AppCommandLineTests
{
    private static CommandLineResult<AppCommandLine> Parse(params string[] args) => CommandLineParser.Parse<AppCommandLine>(args);

    private static CommandLineTarget NewTarget() => new(new SearchQuery(), new ResultViewOptions());

    [Fact]
    public void OptionTable_HasALineForEveryOptionAndNoOther()
    {
        Assert.Equal(
            CommandLineParser.OptionNames<AppCommandLine>().Order(StringComparer.OrdinalIgnoreCase),
            CommandLineMapping.OptionTable.Keys.Order(StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void OptionTable_EachSearchAndViewLineWritesTheFieldOfTheSameName()
    {
        foreach (string name in CommandLineParser.OptionNames<AppCommandLine>().Where(name => !CommandLineMapping.ProgramOptions.Contains(name)))
        {
            CommandLineTarget target = NewTarget();
            target.View.KeepLinesBefore = 99;
            target.View.KeepLinesAfter = 99;
            object field = (object?)target.Query.GetType().GetProperty(name) is null ? target.View : target.Query;
            PropertyInfo targetProperty = field.GetType().GetProperty(name)
                ?? throw new Xunit.Sdk.XunitException($"option {name}: no field of the same name in the query or the view");
            object sample = SampleDifferentFrom(targetProperty.GetValue(field), Nullable.GetUnderlyingType(targetProperty.PropertyType) ?? targetProperty.PropertyType);
            AppCommandLine items = new();
            typeof(AppCommandLine).GetProperty(name)!.SetValue(items, sample);

            CommandLineMapping.ApplyTo(items, target);

            Assert.True(Equals(sample, targetProperty.GetValue(field)), $"option {name} does not reach {field.GetType().Name}.{name}");
        }
    }

    [Fact]
    public void WithFolderWords_FoldersBecomeTheFolderNameOption()
    {
        static bool IsFolder(string path) => !path.EndsWith(".json", StringComparison.Ordinal);
        CommandLineResult<AppCommandLine> Read(params string[] args) => CommandLineMapping.WithFolderWords(Parse(args), @"c:\base", IsFolder);

        // As the Explorer entry writes it: "%V\\." also for the root of a drive.
        Assert.Equal(@"d:\", Read(@"d:\\.").Options.FolderName);
        CommandLineResult<AppCommandLine> line = Read(@"d:\my src\.", "a.json", "sub", "/MatchCase", "Search");
        Assert.Equal("\"d:\\my src\" c:\\base\\sub", line.Options.FolderName);
        Assert.Equal(["a.json"], line.Files);
        Assert.Single(line.Commands);
        Assert.True(line.Options.MatchCase);
        Assert.Equal(@"e:\x d:\y", Read(@"/FolderName=e:\x", @"d:\y").Options.FolderName);
        Assert.Null(Read("a.json").Options.FolderName);
        Assert.Equal([@"d:\my src", @"c:\base\sub"], Core.Search.FolderList.Split(line.Options.FolderName!, IsFolder));
    }

    [Fact]
    public void Text_EachOptionIsReadAgainWithTheSameValue()
    {
        SearchQuery query = new();
        ResultViewOptions view = new();
        string[] names = [.. CommandLineParser.OptionNames<AppCommandLine>().Where(name => !CommandLineMapping.ProgramOptions.Contains(name))];
        object FieldsOf(string name, SearchQuery ofQuery, ResultViewOptions ofView) => typeof(SearchQuery).GetProperty(name) is null ? ofView : ofQuery;
        foreach (string name in names)
        {
            object fields = FieldsOf(name, query, view);
            PropertyInfo field = fields.GetType().GetProperty(name)!;
            // Subfolders must stay on, else the folder depth has no effect.
            if (name != nameof(SearchQuery.IncludeSubfolders))
            {
                field.SetValue(fields, SampleDifferentFrom(field.GetValue(fields), Nullable.GetUnderlyingType(field.PropertyType) ?? field.PropertyType));
            }
        }

        IReadOnlyList<string> words = CommandLineText.Words(query, view, NewTarget());
        CommandLineTarget read = NewTarget();
        CommandLineResult<AppCommandLine> parsed = Parse([.. CommandLineSplitter.Split(CommandLineText.ForCommandFile(words))]);
        CommandLineMapping.ApplyTo(parsed.Options, read);

        Assert.Empty(parsed.Errors);
        Assert.Equal([new CommandCall("Search", null)], parsed.Commands);
        Assert.Equal(names.Length - 1 + 1, words.Count);
        foreach (string name in names)
        {
            PropertyInfo field = FieldsOf(name, query, view).GetType().GetProperty(name)!;
            Assert.Equal(field.GetValue(FieldsOf(name, query, view)), field.GetValue(FieldsOf(name, read.Query, read.View)));
        }
    }

    [Fact]
    public void Text_OnlyWhatDiffersAndHasEffect()
    {
        SearchQuery query = new()
        {
            SearchString = "50% of", FileNames = "*.cs", FolderName = @"d:\src", MatchCase = true, IncludeSubfolders = false,
            // Without effect: the options they belong to are off.
            Columns = "1-3", LimitFolderDepth = true, MaxFolderDepth = 3, ModifiedBetween = true, ModifiedFrom = new DateTime(2026, 1, 1),
        };
        IReadOnlyList<string> words = CommandLineText.Words(query, new ResultViewOptions(), NewTarget());

        Assert.Equal(@"/SearchString=""50% of"" /MatchCase /FileNames=*.cs /FolderName=d:\src /IncludeSubfolders=false Search",
            CommandLineText.ForCommandFile(words));
        Assert.Equal(@"""c:\my apps\g.exe"" /SearchString=""50%% of"" /MatchCase /FileNames=*.cs /FolderName=d:\src /IncludeSubfolders=false Search",
            CommandLineText.ForBatchFile(words, @"c:\my apps\g.exe"));
        // The start values may come from the settings.
        Assert.Equal(["Search"], CommandLineText.Words(query, new ResultViewOptions(), new CommandLineTarget(query.Copy(), new ResultViewOptions())));
    }

    [Fact]
    public void Text_Notes()
    {
        Assert.Equal("", CommandLineText.Notes(new SearchQuery(), "/SearchString=a Search", batchFile: true));
        Assert.Contains("chcp 65001", CommandLineText.Notes(new SearchQuery(), "/SearchString=ä Search", batchFile: true));
        Assert.Contains("left out", CommandLineText.Notes(new SearchQuery { OnlyInFilesOfCurrentResult = true }, "Search", batchFile: true));
        Assert.Contains("earlier lines", CommandLineText.Notes(new SearchQuery(), "Search", batchFile: false));
    }

    [Fact]
    public void OptionTable_ProgramOptions()
    {
        CommandLineTarget target = NewTarget();

        CommandLineMapping.ApplyTo(Parse("/CloseAfterCommandsDone", "/ReopenLastSearches=false").Options, target);

        Assert.True(target.CloseAtEnd);
        Assert.False(target.Reopen);
        Assert.Null(NewTarget().Reopen);
    }

    [Fact]
    public void ApplyTo_OnlyGivenOptions()
    {
        CommandLineTarget target = new(new SearchQuery { FileNames = "*.md", MatchCase = true }, new ResultViewOptions());
        CommandLineResult<AppCommandLine> parsed = Parse(
            "/SearchString=foo", @"/FolderName=""c:\my src""", "/IncludeSubfolders=false", "/RegularExpressionOn=PathName", "/SkipFoldersAsRegex=true", "/LimitFolderDepth=true", "/MaxFolderDepth=2",
            "/ModifiedWithinUnit=hours", "/ModifiedFrom=2026-11-01", "/ReplaceString=bar");

        Assert.Empty(parsed.Errors);
        CommandLineMapping.ApplyTo(parsed.Options, target);

        Assert.Equal("foo", target.Query.SearchString);
        Assert.Equal(@"c:\my src", target.Query.FolderName);
        Assert.False(target.Query.IncludeSubfolders);
        Assert.Equal(RegexTarget.PathName, target.Query.RegularExpressionOn);
        Assert.True(target.Query.SkipFoldersAsRegex);
        Assert.True(target.Query.LimitFolderDepth);
        Assert.Equal(2, target.Query.MaxFolderDepth);
        Assert.Equal(TimeUnit.Hours, target.Query.ModifiedWithinUnit);
        Assert.Equal(new DateTime(2026, 11, 1), target.Query.ModifiedFrom);
        Assert.Equal("bar", target.Query.ReplaceString);
        Assert.Equal("*.md", target.Query.FileNames);
        Assert.True(target.Query.MatchCase);
        Assert.False(target.CloseAtEnd);
    }

    [Fact]
    public void ApplyTo_View_ShowLimitedToKeep()
    {
        CommandLineTarget target = NewTarget();

        CommandLineMapping.ApplyTo(Parse("/KeepLinesBefore=2", "/ShowLinesBefore=5", "/ShowLinesAfter=3").Options, target);

        Assert.Equal(2, target.View.KeepLinesBefore);
        Assert.Equal(2, target.View.ShowLinesBefore);
        Assert.Equal(0, target.View.ShowLinesAfter);
    }

    [Fact]
    public void OpenQuery_ReplacesTheQuery_OptionsOfTheLineWin()
    {
        CommandLineTarget target = NewTarget();
        CommandLineMapping.ApplyTo(Parse("/MatchCase", "/FileNames=*.md").Options, target);

        CommandLineResult<AppCommandLine> line = Parse("OpenQuery=todo", @"/FolderName=d:\other", "/IncludeSubfolders=false", "Search");
        CommandLineMapping.ApplyTo(line.Options, target);
        target.OpenQuery(new SearchQuery { SearchString = "TODO", FileNames = "*.cs", FolderName = @"d:\src", WholeWordsOnly = true }, line.Options);

        Assert.Equal([new CommandCall("OpenQuery", "todo"), new CommandCall("Search", null)], line.Commands);
        Assert.Equal("TODO", target.Query.SearchString);
        Assert.True(target.Query.WholeWordsOnly);
        Assert.Equal(@"d:\other", target.Query.FolderName);
        Assert.False(target.Query.IncludeSubfolders);
        // Set by the line before: the file's values count.
        Assert.False(target.Query.MatchCase);
        Assert.Equal("*.cs", target.Query.FileNames);
    }

    [Fact]
    public void Commands_ParsedInOrder()
    {
        CommandLineResult<AppCommandLine> parsed = Parse("/SearchString=foo", "Search", "SaveResult=out", "Replace", "CmdFile=a.cmd");

        Assert.Equal(
            [new CommandCall("Search", null), new CommandCall("SaveResult", "out"), new CommandCall("Replace", null), new CommandCall("CmdFile", "a.cmd")],
            parsed.Commands);
        Assert.Equal(["OpenQuery", "SaveQuery", "Search", "Replace", "SaveResult", "SaveText", "SaveHtml", "SaveFileListHtml", "SavePdf", "CmdFile"],
            CommandLineParser.CommandNames<AppCommandLine>());
    }

    [Theory]
    [InlineData(new string[0], false)]
    [InlineData(new[] { "/CloseAfterCommandsDone", "/ReopenLastSearches=true" }, false)]
    [InlineData(new[] { "/SearchString=x" }, true)]
    [InlineData(new[] { "/ShowLinesAfter=1" }, true)]
    [InlineData(new[] { "Search" }, true)]
    [InlineData(new[] { @"c:\a.result.json" }, true)]
    public void HasWork(string[] args, bool expected)
    {
        Assert.Equal(expected, CommandLineMapping.HasWork(Parse(args)));
    }

    [Fact]
    public void Reopen_OptionOverridesThenWorkThenSettings()
    {
        AppConfig config = new() { ReopenLastSearchesOnStart = false, ShowLastResultOnStart = true };

        Assert.Equal((true, false), CommandLineMapping.Reopen(true, hasWork: true, config));
        Assert.Equal((false, false), CommandLineMapping.Reopen(false, hasWork: false, config));
        Assert.Equal((false, false), CommandLineMapping.Reopen(null, hasWork: true, config));
        Assert.Equal((false, true), CommandLineMapping.Reopen(null, hasWork: false, config));
    }

    [Fact]
    public void FullPath_RelativeToBaseFolder()
    {
        Assert.Equal(@"d:\cmds\out.result.json", CommandLineMapping.FullPath("out.result.json", @"d:\cmds"));
        Assert.Equal(@"d:\other\a.cmd", CommandLineMapping.FullPath(@"..\other\a.cmd", @"d:\cmds"));
        Assert.Equal(@"e:\x.json", CommandLineMapping.FullPath(@"e:\x.json", @"d:\cmds"));
    }

    [Fact]
    public void HelpText_ListsOptionsAndCommands()
    {
        string help = CommandLineHelp.Text<AppCommandLine>();

        Assert.Contains("/SearchString=text", help);
        Assert.Contains("/MatchCase[=true|false]", help);
        Assert.Contains("/ModifiedWithinUnit=Seconds|Minutes|Hours|Days|Weeks|Months|Years", help);
        Assert.Contains("OpenQuery=file", help);
        Assert.Contains("SaveQuery=file", help);
        Assert.Contains("SaveResult=file", help);
        Assert.Contains("SaveText=file", help);
        Assert.Contains("SavePdf=file", help);
        Assert.Contains("CmdFile=file", help);
    }

    /// <summary>A value of <paramref name="type"/> that differs from <paramref name="current"/>.</summary>
    private static object SampleDifferentFrom(object? current, Type type) =>
        type == typeof(string) ? "sample " + current
        : type == typeof(bool) ? !(bool)current!
        : type == typeof(int) ? (int)current! + 7
        : type == typeof(DateTime) ? new DateTime(2026, 1, 2)
        : type.IsEnum ? Enum.GetValues(type).Cast<object>().Last(value => !value.Equals(current))
        : throw new Xunit.Sdk.XunitException($"no sample for {type.Name}");
}
