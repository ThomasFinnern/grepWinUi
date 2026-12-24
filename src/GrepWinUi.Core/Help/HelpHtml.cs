using System.Net;
using System.Text;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace GrepWinUi.Core.Help;

/// <summary>Pages of the Help menu: the README (Markdown) and the frame both pages share.</summary>
public static class HelpHtml
{
    /// <summary>Id of the README heading "Searching", where the search form is described.</summary>
    public const string SearchFormSection = "searching";

    private const string Css = """
        body { font-family: "Segoe UI", Verdana, sans-serif; font-size: 10.5pt; line-height: 1.45; color: #202020; background: white;
            margin: 0 auto; padding: 8px 24px 40px 24px; max-width: 62em; }
        h1 { font-size: 18pt; margin: 8px 0; }
        h1 img { vertical-align: middle; }
        td img { max-width: 100%; }
        h2 { font-size: 14pt; margin: 26px 0 6px 0; border-bottom: 1px solid #C0C0C0; }
        h3 { font-size: 12pt; margin: 18px 0 4px 0; }
        code { font-family: Consolas, monospace; background: #F0F0F0; padding: 0 3px; white-space: pre-wrap; }
        pre { background: #F0F0F0; padding: 8px; overflow-x: auto; }
        pre code { padding: 0; }
        li { margin: 4px 0; }
        table { border-collapse: collapse; margin: 6px 0; }
        th { text-align: left; background: #EDEDED; }
        th, td { border: 1px solid #D0D0D0; padding: 3px 8px; vertical-align: top; }
        mark { background: #FFF59D; color: green; font-weight: bold; }
        nav { background: #F6F6F6; border: 1px solid #D0D0D0; padding: 6px 12px; }
        nav ul { margin: 0; padding-left: 18px; }
        nav li { margin: 1px 0; }
        nav li.Sub { margin-left: 22px; }
        """;

    // Only what the README needs: more extensions would read special meanings into texts like {file}.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UsePipeTables()
        .DisableHtml()
        .Build();

    /// <summary>A Markdown text as page, with links to its headings of level 2 and 3 on top.</summary>
    /// <param name="title">Page title.</param>
    /// <param name="markdown">The text.</param>
    /// <param name="pngImage">Content of a PNG image by its address in the text, null if unknown. The page has no folder, so images are written into it.</param>
    public static string FromMarkdown(string title, string markdown, Func<string, byte[]?>? pngImage = null)
    {
        MarkdownDocument document = Markdown.Parse(markdown, Pipeline);
        EmbedImages(document, pngImage);
        return Page(title, Contents(document) + document.ToHtml(Pipeline));
    }

    private static void EmbedImages(MarkdownDocument document, Func<string, byte[]?>? pngImage)
    {
        foreach (LinkInline image in document.Descendants<LinkInline>().Where(link => link.IsImage))
        {
            if (pngImage?.Invoke(image.Url ?? "") is byte[] content)
            {
                image.Url = "data:image/png;base64," + Convert.ToBase64String(content);
            }
        }
    }

    /// <summary>The complete page around <paramref name="body"/> (HTML).</summary>
    internal static string Page(string title, string body) =>
        $"<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>{WebUtility.HtmlEncode(title)}</title><style>\n{Css}\n</style></head><body>{body}</body></html>\n";

    /// <summary>List of links; each entry is a heading id, its text and whether it is a heading below the one before (indented).</summary>
    internal static string Links(IEnumerable<(string Id, string Text, bool IsSub)> headings)
    {
        StringBuilder links = new("<nav><ul>");
        foreach ((string id, string text, bool isSub) in headings)
        {
            links.Append(isSub ? "<li class=\"Sub\">" : "<li>").Append("<a href=\"#").Append(WebUtility.HtmlEncode(id)).Append("\">").Append(WebUtility.HtmlEncode(text)).Append("</a></li>");
        }
        return links.Append("</ul></nav>").ToString();
    }

    private static string Contents(MarkdownDocument document) =>
        Links(document.Descendants<HeadingBlock>()
            .Where(heading => heading.Level is 2 or 3)
            .Select(heading => (heading.GetAttributes().Id ?? "", PlainText(heading), heading.Level == 3)));

    private static string PlainText(HeadingBlock heading) =>
        string.Concat(heading.Inline?.Descendants().Select(inline => inline switch
        {
            LiteralInline literal => literal.Content.ToString(),
            CodeInline code => code.Content,
            _ => "",
        }) ?? []);
}
