using System.Text.RegularExpressions;
using GrepWinUi.Core.Help;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Tests;

/// <summary>Pages and texts of the Help menu.</summary>
public sealed partial class HelpTests
{
    public static TheoryData<string> Patterns => [.. RegexReference.Sections.SelectMany(section => section.Examples).Select(example => example.Pattern)];

    [Theory]
    [MemberData(nameof(Patterns))]
    public void RegexReference_ExampleFindsWhatItSays(string pattern)
    {
        RegexExample example = RegexReference.Sections.SelectMany(section => section.Examples).Single(one => one.Pattern == pattern);

        Assert.NotEmpty(example.Found);
        Assert.Equal(example.Found, LineMatcher.RegularExpression(example.Pattern).Find(example.Sample)
            .Select(hit => example.Sample.Substring(hit.Start, hit.Length)));
    }

    [Fact]
    public void RegexReference_Page()
    {
        string page = RegexReference.Page();

        Assert.Contains("<code>&lt;.+?&gt;</code>", page);
        Assert.Contains("<code>a <mark>foo</mark> b</code>", page);
        Assert.Contains("<mark>a→b</mark>", page);
        Assert.Contains("<b>Match case</b>", page);
        Assert.Contains(RegexReference.MicrosoftUrl, page);
        AssertLinksHaveTargets(page, expected: 5);
    }

    [Fact]
    public void Markdown_HeadingsCodeListsAndSafeHtml()
    {
        string page = HelpHtml.FromMarkdown("A & B", "# Top\n\n## One `x`\n\n- **a** `{file}` <script>\n  - b\n\n### Two\n\n[web](https://example.org)\n");

        Assert.Contains("<title>A &amp; B</title>", page);
        Assert.Contains("<li><a href=\"#one-x\">One x</a>", page);
        Assert.Contains("<li class=\"Sub\"><a href=\"#two\">Two</a>", page);
        Assert.Contains("<strong>a</strong> <code>{file}</code> &lt;script&gt;", page);
        Assert.Contains("href=\"https://example.org\"", page);
        Assert.DoesNotContain("<script", page);
        AssertLinksHaveTargets(page, expected: 2);
    }

    [Fact]
    public void Markdown_KnownImagesAreWrittenIntoThePage()
    {
        string page = HelpHtml.FromMarkdown("Help", "# ![](a/icon.png) Top\n\n![](other.png)\n", name => name == "a/icon.png" ? [1, 2, 3] : null);

        Assert.Contains("src=\"data:image/png;base64,AQID\"", page);
        Assert.DoesNotContain("a/icon.png", page);
        Assert.Contains("src=\"other.png\"", page);
    }

    [Fact]
    public void Readme_AllHeadingsLinked()
    {
        string page = HelpHtml.FromMarkdown("Help", File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "README.md")));

        Assert.Contains(">Features</a>", page);
        Assert.Contains(">Command line</a>", page);
        Assert.Contains("%AppData%\\GrepWinUi", page);
        Assert.All(HelpSections.All, id => Assert.Contains($"id=\"{id}\"", page));
        AssertLinksHaveTargets(page, expected: null);
    }

    [Fact]
    public void InfoText_HasVersionsAndNoUserFolder()
    {
        string text = InfoText.Create(new Version(0, 2, 3, 1), "Windows X", ".NET Y", "Z");

        Assert.StartsWith("grepWinUi 0.2.3.1", text);
        Assert.Contains("Windows X", text);
        Assert.Contains(".NET Y", text);
        Assert.Contains("WebView2 Z", text);
        Assert.Contains(@"%AppData%\grepWinUi", text);
        Assert.Contains("not installed", InfoText.Create(new Version(0, 2, 3, 0), "", "", null));
    }

    private static void AssertLinksHaveTargets(string page, int? expected)
    {
        string[] links = [.. Link().Matches(page).Select(match => match.Groups[1].Value)];
        Assert.NotEmpty(links);
        Assert.All(links, id => Assert.Contains($"id=\"{id}\"", page));
        if (expected is int count)
        {
            Assert.Equal(count, links.Length);
        }
    }

    [GeneratedRegex("href=\"#([^\"]+)\"")]
    private static partial Regex Link();
}
