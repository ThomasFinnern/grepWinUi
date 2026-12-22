using GrepWinUi.Core.Search;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace GrepWinUi.App.Results;

/// <summary>
/// Shows an HTML text in a WebView2: directly, or through a temporary file when it is too long for that
/// (<see cref="FileViewHtml.MaxDirectLength"/>). Dispose deletes the file.
/// </summary>
/// <param name="name">Start of the name of the temporary file.</param>
internal sealed class PageLoader(string name) : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), "GrepWinUi", $"{name}_{Guid.NewGuid():N}.html");

    /// <summary>Shows <paramref name="html"/>.</summary>
    /// <returns>Null, or the problem when the temporary file can't be written.</returns>
    public string? Show(WebView2 page, string html) => Show(page.CoreWebView2, html);

    /// <summary>Shows <paramref name="html"/> in a WebView2 without control.</summary>
    /// <returns>Null, or the problem when the temporary file can't be written.</returns>
    public string? Show(CoreWebView2 page, string html)
    {
        if (html.Length <= FileViewHtml.MaxDirectLength)
        {
            page.NavigateToString(html);
            return null;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, html);
            // The query makes the address new, so the same file name is loaded again.
            page.Navigate($"{new Uri(_file).AbsoluteUri}?{Environment.TickCount64}");
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }

    /// <summary>Deletes the temporary file.</summary>
    public void Dispose()
    {
        try
        {
            File.Delete(_file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only a temporary file; Windows cleans the folder up.
        }
    }
}
