using CommandLine;

namespace CommandLine.Tests;

/// <summary>Written options are read again with the same value.</summary>
public sealed class CommandLineWriterTests
{
    private sealed class Items
    {
        [Option("text")]
        public string? Text { get; set; }
    }

    [Theory]
    [InlineData("foo", "/Text=foo")]
    [InlineData("", "/Text=")]
    [InlineData(@"c:\src\", @"/Text=c:\src\")]
    [InlineData(@"c:\my src\", @"/Text=""c:\my src\\""")]
    [InlineData(@"""c:\my src"" d:\x", @"/Text=""\""c:\my src\"" d:\x""")]
    [InlineData("\"foo\"", @"/Text=""\""\""foo\""\""""")]
    [InlineData(@"\""", @"/Text=""\\\""""")]
    [InlineData("a=b & c|d", @"/Text=""a=b & c|d""")]
    [InlineData("\t", "/Text=\"\t\"")]
    [InlineData("\"", @"/Text=""\""""")]
    public void Option_Text_ReadAgain(string value, string expected)
    {
        string word = CommandLineWriter.Option("Text", value);

        Assert.Equal(expected, word);
        IReadOnlyList<string> words = CommandLineSplitter.Split(word + " x");
        Assert.Equal(2, words.Count);
        Assert.Equal(value, CommandLineParser.Parse<Items>(words).Options.Text);
    }

    [Fact]
    public void Option_OtherTypes()
    {
        Assert.Equal("/A", CommandLineWriter.Option("A", true));
        Assert.Equal("/A=false", CommandLineWriter.Option("A", false));
        Assert.Equal("/A=12", CommandLineWriter.Option("A", 12));
        Assert.Equal("/A=Monday", CommandLineWriter.Option("A", DayOfWeek.Monday));
        Assert.Equal("/A=2026-11-01", CommandLineWriter.Option("A", new DateTime(2026, 11, 1)));
        Assert.Equal("/A=2026-11-01T14:30:05", CommandLineWriter.Option("A", new DateTime(2026, 11, 1, 14, 30, 5)));
    }

    [Theory]
    [InlineData("/A=x", "/A=x")]
    [InlineData("/A=\"50% & more\"", "/A=\"50%% & more\"")]
    [InlineData("/A=\"a\\\"b&c\"", "/A=^\"a\\^\"b^&c^\"")]
    public void ForBatchFile(string word, string expected) => Assert.Equal(expected, CommandLineWriter.ForBatchFile(word));
}
