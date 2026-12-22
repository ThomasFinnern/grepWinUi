using System.Text;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Page of the file view: the whole file with line numbers, hits as in the matching lines pane
/// (class <c>Token</c>), the current one also with class <c>Current</c>. Style sheet: <see cref="ResultCss.FileViewFileName"/>.
/// </summary>
public static class FileViewHtml
{
    /// <summary>
    /// Longest page given to WebView2 as text (<c>NavigateToString</c> takes about 2 MB);
    /// a longer page goes through a temporary file.
    /// </summary>
    public const int MaxDirectLength = 1_000_000;

    /// <summary>Script of the page: <c>showHit(i)</c> marks hit i as the current one and scrolls to it.</summary>
    public const string Script = ResultPageScript.ScrollToMatch + "\n" + """
        var hits = document.getElementsByClassName('Token');
        var currentHit = null;
        function showHit(index) {
            if (currentHit) { currentHit.classList.remove('Current'); }
            currentHit = hits[index] || null;
            if (currentHit) {
                currentHit.classList.add('Current');
                scrollToMatch(currentHit);
            }
        }
        """;

    /// <summary>Script call that makes hit number <paramref name="index"/> (from 0) the current one.</summary>
    public static string ShowHit(int index) => $"showHit({index});";

    /// <summary>The page; it opens at hit <paramref name="currentHit"/>.</summary>
    /// <param name="content">The file.</param>
    /// <param name="css">Style sheet text.</param>
    /// <param name="background">Background used when the CSS sets none.</param>
    /// <param name="currentHit">Index of the hit to show first.</param>
    /// <param name="parts">Searched columns / fields: the rest of each line gets class <c>NotSearched</c>; null: whole lines.</param>
    public static string Page(FileContent content, string css, string background, int currentHit = 0, LineParts? parts = null)
    {
        StringBuilder body = new();
        if (content.Problem is string problem)
        {
            body.Append("<p class=\"Problem\">").Append(ResultPageHtml.Encode(problem)).Append("</p>\n");
        }
        foreach (LineMatch line in content.Lines)
        {
            body.Append("<div class=\"Line\"><span class=\"LineNumber\">").Append(ResultPageHtml.LineNumber(line.LineNumber)).Append(": </span>")
                .Append(ResultPageHtml.MarkHits(line, ResultPageHtml.SearchedParts(line.Text, parts))).Append("</div>\n");
        }
        return ResultPageHtml.Page(css, background, body.ToString(), script: Script + "\n" + ShowHit(currentHit));
    }
}
