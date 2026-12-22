using GrepWinUi.App.Results;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>File → Print result.</summary>
public sealed partial class MainForm
{
    /// <summary>Prints the active window's result (file list and matching lines, its view options).</summary>
    private void PrintResult()
    {
        if (ActiveMdiChild is not ResultForm { Result: SearchResult { Files.Count: > 0 } result } form)
        {
            return;
        }
        using PrintForm print = new(WebViewEnvironment(), ResultPrintHtml.Page(result, form.ViewOptions, DateTime.Now));
        print.ShowDialog(this);
    }
}
