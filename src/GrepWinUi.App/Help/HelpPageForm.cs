using GrepWinUi.App.Results;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace GrepWinUi.App.Help;

/// <summary>Window with one help page; stays open beside the main window. Esc or Ctrl+W closes it, Ctrl+F searches the page.</summary>
internal sealed class HelpPageForm : Form
{
    private readonly WebView2 _page = new() { Dock = DockStyle.Fill };
    private readonly PageLoader _loader = new("Help");

    /// <summary>Creates the window for one page.</summary>
    /// <param name="title">Window title.</param>
    /// <param name="webViewEnvironment">Shared WebView2 environment.</param>
    /// <param name="html">The page.</param>
    public HelpPageForm(string title, Task<CoreWebView2Environment> webViewEnvironment, string html)
    {
        Text = title;
        Icon = AppIcon.Shared;
        Size = new Size(900, 700);
        MinimumSize = new Size(400, 300);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        KeyPreview = true;
        Controls.Add(_page);

        KeyDown += CloseOnKey;
        // Keys inside the page don't reach the form by themselves.
        _page.KeyDown += CloseOnKey;
        Shown += (_, _) => _ = LoadAsync(webViewEnvironment, html);
    }

    private void CloseOnKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyData is Keys.Escape or (Keys.Control | Keys.W))
        {
            e.Handled = true;
            BeginInvoke(Close);
        }
    }

    /// <summary>Loads the page; a problem is shown as message. Never throws.</summary>
    private async Task LoadAsync(Task<CoreWebView2Environment> webViewEnvironment, string html)
    {
        try
        {
            await _page.EnsureCoreWebView2Async(await webViewEnvironment);
            if (IsDisposed)
            {
                return;
            }
            _page.CoreWebView2.NavigationStarting += (_, e) => e.Cancel = OpenedInBrowser(e.Uri);
            _page.CoreWebView2.NewWindowRequested += (_, e) => e.Handled = OpenedInBrowser(e.Uri);
            if (_loader.Show(_page, html) is string problem)
            {
                ShowProblem(problem);
            }
            _page.Focus();
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            if (!IsDisposed)
            {
                ShowProblem("The help needs the Microsoft Edge WebView2 Runtime.\n\n" + ex.Message);
            }
        }
    }

    private bool OpenedInBrowser(string address)
    {
        if (!WebLink.IsWeb(address))
        {
            return false;
        }
        // Not inside the WebView2 event: starting the browser may take a moment.
        BeginInvoke(() => WebLink.Open(this, address));
        return true;
    }

    private void ShowProblem(string problem) =>
        MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>Removes the temporary page.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _loader.Dispose();
        base.OnFormClosed(e);
    }
}
