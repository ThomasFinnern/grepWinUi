using GrepWinUi.Core.Search;
using Microsoft.Web.WebView2.WinForms;

namespace GrepWinUi.App.Results;

/// <summary>Search → Select all (Ctrl+A).</summary>
internal sealed partial class ResultForm
{
    private WebView2? _lastPane;

    /// <summary>
    /// Selects the text of the input field with the cursor, else everything in the pane with the focus. When neither has it:
    /// the pane of the last call, at first the matching lines.
    /// </summary>
    public void SelectAll()
    {
        if (FocusedControl() is TextBoxBase { Focused: true } input)
        {
            input.SelectAll();
            return;
        }
        // A click into a page moves the focus, but WinForms raises no event for it: ask the panes.
        WebView2 pane = _fileListPane.ContainsFocus ? _fileListPane
            : _matchingLinesPane.ContainsFocus ? _matchingLinesPane
            : _lastPane ?? _matchingLinesPane;
        _lastPane = pane;
        if (pane.CoreWebView2 is not null)
        {
            // Ctrl+C then copies from this pane.
            pane.Focus();
            _ = pane.ExecuteScriptAsync(ResultPageScript.SelectAll);
        }
    }

    /// <summary>The innermost control with the focus (a number field holds its own text box).</summary>
    private Control? FocusedControl()
    {
        Control? control = ActiveControl;
        while (control is ContainerControl { ActiveControl: Control inner })
        {
            control = inner;
        }
        return control;
    }
}
