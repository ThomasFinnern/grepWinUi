using System.Runtime.InteropServices;
using System.Text.Json;
using GrepWinUi.App.Results;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace GrepWinUi.App.Help;

/// <summary>Window with one help page; stays open beside the main window. Esc or Ctrl+W closes it, Ctrl+F searches the page.</summary>
internal sealed class HelpPageForm : Form
{
    private readonly WebView2 _page = new() { Dock = DockStyle.Fill };
    private readonly PageLoader _loader = new("Help");
    private bool _isLoaded;
    private string? _section;
    private IReadOnlyList<Form> _returnTo = [];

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

    /// <summary>
    /// F1 in a modal dialog (or the file view): brings the window to the front, usable although the dialog blocks the other windows, and
    /// scrolls to a heading. Closing the window goes back to the dialog.
    /// </summary>
    /// <param name="dialog">The window where F1 was pressed.</param>
    /// <param name="section">Id of the heading.</param>
    public void ShowFromDialog(Form dialog, string section)
    {
        // With the dialogs below it: it may be closed before the help is.
        List<Form> dialogs = [];
        for (Form? form = dialog; form is not null; form = form.Owner)
        {
            dialogs.Add(form);
        }
        _returnTo = dialogs;
        _section = section;
        // A window that was open before the dialog was disabled by it.
        EnableWindow(Handle, true);
        Activate();
        ScrollToSection();
    }

    /// <summary>Scrolls to the wanted heading, once the page is there.</summary>
    private void ScrollToSection()
    {
        if (_isLoaded && _section is string section)
        {
            _section = null;
            _ = _page.CoreWebView2.ExecuteScriptAsync($"document.getElementById({JsonSerializer.Serialize(section)})?.scrollIntoView()");
        }
    }

    [DllImport("user32.dll")]
    private static extern bool EnableWindow(IntPtr window, bool enable);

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
            _page.CoreWebView2.NavigationCompleted += (_, _) =>
            {
                _isLoaded = true;
                ScrollToSection();
            };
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

    /// <summary>Removes the temporary page; goes back to the dialog the help was opened from, if it is still open.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _loader.Dispose();
        _returnTo.FirstOrDefault(form => form is { IsDisposed: false, Visible: true })?.Activate();
        base.OnFormClosed(e);
    }
}
