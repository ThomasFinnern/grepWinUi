using System.Globalization;
using System.Text;
using GrepWinUi.Core.AppData.Config;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Page for File → Print result: title, search details, file list, then the matching lines with the view options of
/// the window. Own fixed style for paper (not the style sheets of the panes): black on white, long lines wrap, hits
/// bold and underlined, a file name stays with its first line, the table header is repeated on each sheet.
/// </summary>
public static class ResultPrintHtml
{
    private const string Css = """
        body { font-family: Verdana, sans-serif; font-size: 8pt; color: black; background: white; margin: 0; }
        h1 { font-size: 13pt; margin: 0 0 4px 0; overflow-wrap: anywhere; }
        h2 { font-size: 10pt; margin: 14px 0 4px 0; break-after: avoid; }
        p { margin: 2px 0; overflow-wrap: anywhere; }
        .Problem, .NotFound { font-weight: bold; }
        table { border-collapse: collapse; width: 100%; }
        th { text-align: left; border-bottom: 1px solid black; padding: 1px 8px 1px 0; }
        td { vertical-align: top; padding: 1px 8px 1px 0; border-bottom: 1px solid #CCCCCC; }
        tr { break-inside: avoid; }
        .FileName, .Folder { overflow-wrap: anywhere; }
        .FileName { min-width: 14em; }
        .Matches, .Size, .Modified { white-space: nowrap; }
        .FileNameTitle { font-weight: bold; font-size: 9pt; margin-top: 8px; border-top: 1px solid black; padding-top: 2px;
            overflow-wrap: anywhere; break-after: avoid; }
        .Line { white-space: pre-wrap; overflow-wrap: anywhere; break-inside: avoid; }
        .FixedFont .Line { font-family: Consolas, monospace; }
        .LineNumber { font-weight: bold; }
        .Token { font-weight: bold; text-decoration: underline; }
        .NotSearched { color: #909090; }
        .TooManyLines { font-weight: bold; }
        .ContextLine { color: #505050; }
        .Gap { height: 0.8em; }
        """;

    /// <summary>The complete page.</summary>
    /// <param name="result">Result to print.</param>
    /// <param name="view">View options of the window (its title option is not used: the page always has a title).</param>
    /// <param name="printedAt">Time shown as "Printed".</param>
    public static string Page(SearchResult result, ResultViewOptions view, DateTime printedAt)
    {
        string title = ResultPageHtml.Encode($"{ResultPageHtml.LinesTitleKind(result.Query)} '{result.Query.SearchString}'");
        StringBuilder page = new();
        page.Append("<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>").Append(title).Append("</title><style>\n")
            .Append(Css).Append("\n</style></head><body").Append(view.FixedFont ? " class=\"FixedFont\"" : "").Append("><h1>")
            .Append(title).Append("</h1><p>").Append(ResultPageHtml.Encode(ResultPageHtml.Summary(result))).Append("</p><p>Printed: ")
            .Append(ResultPageHtml.Encode(printedAt.ToString("g", CultureInfo.CurrentCulture))).Append("</p>")
            .Append(ResultPageHtml.Problems(result));
        if (result.Files.Count > 0)
        {
            page.Append("<h2>File list</h2>").Append(BreakAtBackslash(ResultPageHtml.FileTable(result)));
            // Without lines the second part would only repeat the file list.
            if (view.ShowFileContents && !ResultMode.Of(result.Query).NoLines)
            {
                string lines = ResultPageHtml.Lines(result, view, ResultPageHtml.MaxLines, out string? tooMany);
                page.Append("<h2>Matching lines</h2>")
                    .Append(tooMany is null ? "" : $"<p class=\"TooManyLines\">{ResultPageHtml.Encode(tooMany)}</p>")
                    .Append(BreakAtBackslash(lines));
            }
        }
        return page.Append("</body></html>\n").ToString();
    }

    /// <summary>Lets long paths wrap after a "\" instead of inside a name.</summary>
    private static string BreakAtBackslash(string html) => html.Replace("\\", "\\<wbr>", StringComparison.Ordinal);
}
