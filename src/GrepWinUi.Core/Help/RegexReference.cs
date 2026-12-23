using System.Net;
using System.Text;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Help;

/// <summary>One row of the reference.</summary>
/// <param name="Pattern">Regular expression.</param>
/// <param name="Meaning">What it finds.</param>
/// <param name="Sample">Example line.</param>
/// <param name="Found">Hits in <paramref name="Sample"/>, "Match case" off (checked by a test).</param>
public sealed record RegexExample(string Pattern, string Meaning, string Sample, params string[] Found);

/// <summary>A table of the reference.</summary>
public sealed record RegexSection(string Id, string Title, IReadOnlyList<RegexExample> Examples);

/// <summary>Help → RegEx Info: short reference of regular expressions as grepWinUi uses them.</summary>
public static class RegexReference
{
    /// <summary>Complete reference of the .NET regular expressions.</summary>
    public const string MicrosoftUrl = "https://learn.microsoft.com/dotnet/standard/base-types/regular-expression-language-quick-reference";

    /// <summary>All tables in page order.</summary>
    public static IReadOnlyList<RegexSection> Sections { get; } =
    [
        new("characters", "Characters",
        [
            new("foo", "exactly this text", "a foo b", "foo"),
            new("f.o", "`.` = any one character", "foo f-o fo", "foo", "f-o"),
            new(@"a\.b", @"`\` before a special character: the character itself. Special are `\ * + ? | { [ ( ) ^ $ .`", "a.b axb", "a.b"),
            new("[abc]", "one of these characters", "xaybz", "a", "b"),
            new("[^abc]", "one character that is none of these", "abxc", "x"),
            new("[0-9a-f]", "one character of these ranges", "xyz7e", "7", "e"),
            new(@"\d", @"a digit (`\D`: no digit)", "a1b2", "1", "2"),
            new(@"\w", @"a letter, digit or `_` (`\W`: none of them)", "a_1 -", "a", "_", "1"),
            new(@"a\sb", @"`\s` = a blank or tab (`\S`: none of them)", "a b ab", "a b"),
            new(@"a\tb", @"`\t` = a tab", "a\tb a b", "a\tb"),
        ]),
        new("repeats", "Repeats",
        [
            new("ab*c", "`*` = the character before it 0 times or more", "ac abc abbc", "ac", "abc", "abbc"),
            new("ab+c", "`+` = once or more", "ac abc abbc", "abc", "abbc"),
            new("colou?r", "`?` = 0 times or once", "color colour", "color", "colour"),
            new(@"\d{4}", "`{4}` = exactly 4 times", "12 2026", "2026"),
            new(@"\b\d{2,3}\b", "`{2,3}` = 2 to 3 times (`{2,}`: 2 times or more)", "1 12 123 1234", "12", "123"),
            new("<.+>", "a repeat takes as much as possible", "<a> <b>", "<a> <b>"),
            new("<.+?>", "`?` behind a repeat: as little as possible", "<a> <b>", "<a>", "<b>"),
        ]),
        new("positions", "Positions",
        [
            new("^foo", "`^` = start of the line", "foo foo", "foo"),
            new("bar$", "`$` = end of the line", "bar bar", "bar"),
            new(@"\bfoo\b", @"`\b` = start or end of a word", "foo food", "foo"),
            new(@"\d+(?= EUR)", "`(?=...)` = followed by this text, which is not part of the hit", "5 USD 7 EUR", "7"),
            new(@"foo(?!\()", "`(?!...)` = not followed by it", "foo( foo;", "foo"),
            new(@"(?<=\$)\d+", "`(?<=...)` = with this text before it", "12 $34", "34"),
            new(@"(?<!\$)\b\d+", "`(?<!...)` = without it", "12 $34", "12"),
        ]),
        new("groups", "Groups and alternatives",
        [
            new("cat|dog", "`|` = one of several texts", "a cat, a dog", "cat", "dog"),
            new("(public|private) void", "`( )` = limits the alternatives", "public void private int", "public void"),
            new("(ab)+", "a repeat for the whole group", "ababx", "abab"),
            new(@"\b(\w+) \1\b", @"`\1` = the text of the first group again", "it is is so", "is is"),
            new("(?-i:Foo)", "upper / lower case counts in this part", "foo Foo", "Foo"),
        ]),
    ];

    /// <summary>What is special in grepWinUi (texts with `code` marks).</summary>
    public static IReadOnlyList<string> Notes { get; } =
    [
        "Tick **Regular expression** in the search properties (Ctrl+F). Without it, all characters are normal text.",
        "Each line is searched on its own: a hit never goes beyond the end of its line, `^` and `$` are its start and end.",
        "**Match case** off: upper and lower case are the same, also in `[a-z]`.",
        "**Whole words only:** no letter, digit or `_` directly before or after the hit. **Match whole line:** the expression covers the whole line, except blanks at its start and end.",
        "**Only in columns / Only in fields:** `^` and `$` are the start and end of the part or field.",
        "**Replace:** `$1` or `${name}` in the replace string is the text of that group, `$0` the whole hit, `$$` a dollar sign; `$name` and all other text stay as typed. Example: `foo\\((\\d+)\\)` replaced by `bar[$1]` makes `foo(12)` to `bar[12]`.",
        "One line may take at most 2 seconds; expressions with repeats inside repeats, like `(a+)+$`, can be that slow.",
    ];

    /// <summary>The page; the hits in the examples are found and marked by the program's own search.</summary>
    public static string Page()
    {
        StringBuilder body = new("<h1>Regular expressions</h1>");
        body.Append(HelpHtml.Links([.. Sections.Select(section => (section.Id, section.Title, false)), ("notes", "In grepWinUi", false)]));
        foreach (RegexSection section in Sections)
        {
            body.Append("<h2 id=\"").Append(section.Id).Append("\">").Append(Encode(section.Title))
                .Append("</h2><table><tr><th>Expression</th><th>Finds</th><th>Example</th></tr>");
            foreach (RegexExample example in section.Examples)
            {
                body.Append("<tr><td><code>").Append(Encode(example.Pattern)).Append("</code></td><td>").Append(Format(example.Meaning))
                    .Append("</td><td><code>").Append(Marked(example)).Append("</code></td></tr>");
            }
            body.Append("</table>");
        }
        body.Append("<h2 id=\"notes\">In grepWinUi</h2><ul>");
        foreach (string note in Notes)
        {
            body.Append("<li>").Append(Format(note)).Append("</li>");
        }
        body.Append("</ul><p>Complete reference: <a href=\"").Append(MicrosoftUrl).Append("\">Regular expression language (Microsoft)</a></p>");
        return HelpHtml.Page("RegEx Info", body.ToString());
    }

    private static string Marked(RegexExample example)
    {
        StringBuilder text = new();
        int end = 0;
        foreach (Hit hit in LineMatcher.RegularExpression(example.Pattern).Find(example.Sample))
        {
            text.Append(Visible(example.Sample[end..hit.Start])).Append("<mark>")
                .Append(Visible(example.Sample.Substring(hit.Start, hit.Length))).Append("</mark>");
            end = hit.Start + hit.Length;
        }
        return text.Append(Visible(example.Sample[end..])).ToString();
    }

    private static string Visible(string text) => Encode(text.Replace('\t', '→'));

    /// <summary>`code` and **bold** as HTML.</summary>
    private static string Format(string text)
    {
        string[] parts = text.Split('`');
        return string.Concat(parts.Select((part, index) => index % 2 == 1
            ? $"<code>{Encode(part)}</code>"
            : string.Concat(Encode(part).Split("**").Select((bold, number) => number % 2 == 1 ? $"<b>{bold}</b>" : bold))));
    }

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
