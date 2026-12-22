using System.Text;
using System.Text.RegularExpressions;

namespace GrepWinUi.Core.Search;

/// <summary>One CSS selector the HTML of a result pane uses.</summary>
/// <param name="Selector">Selector as written in the standard style sheet, e.g. ".Token" or "tr.highlight td".</param>
/// <param name="Element">HTML element(s) it applies to, e.g. "span".</param>
/// <param name="Meaning">What it marks on the page (and which view option shows it).</param>
public sealed record CssClassInfo(string Selector, string Element, string Meaning);

/// <summary>
/// Fixed info for the Settings pages "… CSS" (button "Classes and standard values"): the selectors the pages
/// of <see cref="ResultPageHtml"/> use, what they mark, and their standard values taken from a style sheet.
/// </summary>
public static partial class ResultCssInfo
{
    /// <summary>Selectors of the file list pane (<see cref="ResultCss.FileListFileName"/>).</summary>
    public static IReadOnlyList<CssClassInfo> FileList { get; } =
    [
        new("body", "body", "Whole pane: font, size, text and background colour, margin (without a background colour: the Windows window colour)."),
        new(".HeaderFoundFiles", "div", "Blue header block: searched string and summary."),
        new(".HeaderFoundFiles h1", "h1", "Header line 1: \"Results for searched string: '…'\"."),
        new(".HeaderFoundFiles h2", "h2", "Header line 2: summary (found matches, files, folder, time)."),
        new(".Problem", "p", "A problem of the search (missing folder, unreadable file, …)."),
        new(".NotFound", "p", "\"Found no matches for '…'\" when there is no file."),
        new("table", "table", "Table of the found files."),
        new("th", "th", "Column titles: File name, Folder, Matches / Lines, Size, Date/Time."),
        new("td", "td", "Table cells (also with the classes FileName, Folder, Matches, Size, Modified of their column)."),
        new(".FileName", "th, td", "File name column."),
        new(".Folder", "th, td", "Folder column."),
        new(".Matches", "th, td", "Count column: Matches, or Lines with \"Non matching lines\" (missing with \"File names only\")."),
        new(".Size", "th, td", "Size column (bytes)."),
        new(".Modified", "th, td", "Date/Time column (last change of the file)."),
        new("td.FileName div", "div", "File name inside its cell; long names are cut with \"…\" (full name as tooltip)."),
        new("tr:hover td", "td", "Row under the mouse."),
        new("tr.highlight td", "td", "Row of the clicked file (its lines are shown in the matching lines pane)."),
    ];

    /// <summary>Selectors of the matching lines pane (<see cref="ResultCss.MatchingLinesFileName"/>).</summary>
    public static IReadOnlyList<CssClassInfo> MatchingLines { get; } =
    [
        new("body", "body", "Whole pane: font, size, text and background colour, margin (without a background colour: the Windows window colour)."),
        new(".HeaderFoundToken", "div", "Blue header block (view option Title)."),
        new(".HeaderFoundToken h1", "h1", "Header text: \"Lines with '…'\" (or Lines without / Files with / Files without)."),
        new(".NotFound", "p", "\"Found no matches for '…'\"."),
        new(".TooManyLines", "p", "Note on top when only the first lines are shown, with the button \"Show all\"."),
        new(".FileNameTitle", "div", "Full path above the lines of a file (view option File names; id \"file-N\")."),
        new(".Line", "div", "One line: line number and text (view option File contents)."),
        new(".FixedFont .Line", "div", "A line with view option Fixed font (the body then has the class FixedFont)."),
        new(".LineNumber", "span", "Line number \"000012: \" in front of a line (view option Line numbers)."),
        new(".Token", "span", "A hit of the search string."),
        new(".NotSearched", "span", "Text outside of the searched columns / fields (Only in columns, Only in fields)."),
        new(".Token.Current", "span", "The current match (View → Next match / Previous match)."),
        new(".Line.Current", "div", "The current line with \"Non matching lines\" (Next match / Previous match)."),
        new(".ContextLine", "div", "A line before / after a matching line (class \"Line ContextLine\"; Pre. / Post. lines)."),
        new(".Gap", "div", "Space between groups of lines that don't follow each other."),
    ];

    /// <summary>Selectors of the file view (<see cref="ResultCss.FileViewFileName"/>).</summary>
    public static IReadOnlyList<CssClassInfo> FileView { get; } =
    [
        new("body", "body", "Whole page: font, size, text and background colour, margin (without a background colour: the Windows window colour)."),
        new(".Problem", "p", "Note above the text: file not readable, too large, …"),
        new(".Line", "div", "One line of the file: line number and text."),
        new(".LineNumber", "span", "Line number \"000012: \" in front of a line."),
        new(".Token", "span", "A hit of the search string."),
        new(".NotSearched", "span", "Text outside of the searched columns / fields (Only in columns, Only in fields)."),
        new(".Token.Current", "span", "The current hit (buttons < and >)."),
    ];

    /// <summary>Selectors of the pane of <paramref name="fileName"/>; empty for unknown names.</summary>
    public static IReadOnlyList<CssClassInfo> For(string fileName) => fileName switch
    {
        ResultCss.FileListFileName => FileList,
        ResultCss.MatchingLinesFileName => MatchingLines,
        ResultCss.FileViewFileName => FileView,
        _ => [],
    };

    /// <summary>
    /// Rules of a style sheet: selector → its declarations on one line ("color: green; font-weight: bold;").
    /// Comments are removed; a selector list "a, b" gives one entry per selector; a later rule for the same
    /// selector adds its declarations. Simple parser for plain style sheets (no @media blocks).
    /// </summary>
    public static IReadOnlyDictionary<string, string> Rules(string css)
    {
        Dictionary<string, string> rules = new(StringComparer.Ordinal);
        string text = CommentRegex().Replace(css, " ");
        foreach (Match rule in RuleRegex().Matches(text))
        {
            string declarations = Collapse(rule.Groups["body"].Value);
            foreach (string selector in rule.Groups["selector"].Value.Split(','))
            {
                string key = Collapse(selector);
                if (key.Length > 0)
                {
                    rules[key] = rules.TryGetValue(key, out string? before) ? Collapse(before + " " + declarations) : declarations;
                }
            }
        }
        return rules;
    }

    /// <summary>
    /// Info text of the pane of <paramref name="fileName"/>: per selector its element, meaning and the standard
    /// values from <paramref name="standardCss"/> ("(no standard rule)" when the style sheet has none).
    /// </summary>
    public static string Text(string fileName, string standardCss)
    {
        IReadOnlyDictionary<string, string> rules = Rules(standardCss);
        string pane = fileName switch
        {
            ResultCss.FileListFileName => "file list pane",
            ResultCss.FileViewFileName => "file view",
            _ => "matching lines pane",
        };
        StringBuilder text = new();
        text.AppendLine($"CSS selectors of the {pane} ({fileName}) and their standard values.")
            .AppendLine("Your style sheet may set any CSS property for them; rules for other elements work too.")
            .AppendLine();
        foreach (CssClassInfo info in For(fileName))
        {
            text.AppendLine($"{info.Selector}   ({info.Element})")
                .AppendLine($"    {info.Meaning}")
                .AppendLine($"    standard: {(rules.TryGetValue(info.Selector, out string? values) ? values : "(no standard rule)")}")
                .AppendLine();
        }
        return text.ToString().TrimEnd();
    }

    private static string Collapse(string text) => WhitespaceRegex().Replace(text, " ").Trim();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex RuleRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
