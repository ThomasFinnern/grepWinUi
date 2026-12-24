using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace GrepWinUi.App.Results;

/// <summary>
/// File → Print result: shows the page (<see cref="Core.Search.ResultPrintHtml"/>) and opens the print dialog of
/// WebView2 in it (preview, printer, paper, "Save as PDF"). The window stays open until Exit, so a running print
/// job is not cut off; "Print..." opens the dialog again.
/// </summary>
internal sealed class PrintForm : Form
{
    private readonly WebView2 _page = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.White };
    private readonly Button _print = new() { Text = "Print...", Width = 75, Height = 27, Enabled = false };
    private readonly Label _problem = new() { AutoSize = true, Margin = new Padding(12, 9, 12, 0) };
    private readonly PageLoader _loader = new("Print");

    /// <summary>Creates the window for one page.</summary>
    /// <param name="webViewEnvironment">Shared WebView2 environment.</param>
    /// <param name="html">Page to print.</param>
    public PrintForm(Task<CoreWebView2Environment> webViewEnvironment, string html)
    {
        Text = "Print result";
        Icon = AppIcon.Shared;
        Size = new Size(1000, 750);
        MinimumSize = new Size(600, 450);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;

        Button exit = new() { Text = "Exit", Width = 75, Height = 27, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        exit.Click += (_, _) => Close();
        CancelButton = exit;
        _print.Click += (_, _) => ShowPrintDialog();
        FlowLayoutPanel buttons = new() { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([_print, _problem]);
        TableLayoutPanel bar = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, Padding = new Padding(4) };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.Controls.Add(buttons, 0, 0);
        bar.Controls.Add(exit, 1, 0);
        Controls.Add(_page);
        Controls.Add(bar);

        // Esc inside the page doesn't reach the form by itself.
        _page.KeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Escape)
            {
                e.Handled = true;
                BeginInvoke(Close);
            }
        };
        _page.NavigationCompleted += (_, e) =>
        {
            _print.Enabled = e.IsSuccess;
            if (e.IsSuccess)
            {
                ShowPrintDialog();
            }
        };
        Shown += (_, _) => _ = LoadAsync(webViewEnvironment, html);
    }

    private void ShowPrintDialog() => _page.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);

    /// <summary>Loads the page; problems are shown in the bar. Never throws.</summary>
    private async Task LoadAsync(Task<CoreWebView2Environment> webViewEnvironment, string html)
    {
        try
        {
            await _page.EnsureCoreWebView2Async(await webViewEnvironment);
            if (!IsDisposed && _loader.Show(_page, html) is string problem)
            {
                _problem.Text = "Printing not possible: " + problem;
            }
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            if (!IsDisposed)
            {
                _problem.Text = "Printing needs the Microsoft Edge WebView2 Runtime.";
            }
        }
    }

    /// <summary>Removes the temporary page.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _loader.Dispose();
        base.OnFormClosed(e);
    }
}
