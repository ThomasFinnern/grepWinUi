using System.ComponentModel;
using System.Diagnostics;
using GrepWinUi.Core.Search;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using SaveAndLoad;

namespace GrepWinUi.App.Results;

/// <summary>
/// File view (double click on a file in the file list): the whole file read-only with line numbers and marked hits
/// (<see cref="FileContent"/>, <see cref="FileViewHtml"/>). Buttons: previous / next hit, previous / next file of the
/// result, Edit (external editor at the current hit), Exit (Esc).
/// </summary>
internal sealed class FileViewForm : Form
{
    private readonly WebView2 _page = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = SystemColors.Window };
    private readonly Button _previousFile = NavigationButton("<<");
    private readonly Button _previousHit = NavigationButton("<");
    private readonly Button _nextHit = NavigationButton(">");
    private readonly Button _nextFile = NavigationButton(">>");
    private readonly Button _edit = new() { Text = "Edit", Width = 75, Height = 27, Margin = new Padding(12, 3, 3, 3) };
    private readonly ExternalEditor _editor = ExternalEditor.FirstExisting(ExternalEditor.Standard, File.Exists);
    private readonly Label _positionText = new() { AutoSize = true, Margin = new Padding(12, 9, 12, 0) };
    private readonly ToolTip _toolTip = new();
    private readonly StorageFolders _cssFolders;
    private readonly Task<bool> _pageReady;
    private readonly string _largePage = Path.Combine(Path.GetTempPath(), "GrepWinUi", $"FileView_{Guid.NewGuid():N}.html");
    private CancellationTokenSource? _loading;
    private SearchResult? _result;
    private FileContent? _content;
    private FileViewPosition _position = new(0, 0);

    /// <summary>Creates the window; <see cref="ShowFile"/> fills it.</summary>
    /// <param name="webViewEnvironment">Shared WebView2 environment.</param>
    /// <param name="cssFolders">User and defaults folder of the style sheets.</param>
    public FileViewForm(Task<CoreWebView2Environment> webViewEnvironment, StorageFolders cssFolders)
    {
        _cssFolders = cssFolders;
        Text = "File view";
        Size = new Size(900, 650);
        MinimumSize = new Size(480, 250);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;

        Button exit = new() { Text = "Exit", Width = 75, Height = 27, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        exit.Click += (_, _) => Close();
        CancelButton = exit;
        FlowLayoutPanel buttons = new() { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([_previousFile, _previousHit, _nextHit, _nextFile, _edit, _positionText]);
        // Exit in a column of its own: always at the right edge.
        TableLayoutPanel bar = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, Padding = new Padding(4) };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.Controls.Add(buttons, 0, 0);
        bar.Controls.Add(exit, 1, 0);
        Controls.Add(_page);
        Controls.Add(bar);

        _toolTip.SetToolTip(_previousFile, "Previous file of the result");
        _toolTip.SetToolTip(_previousHit, "Previous hit");
        _toolTip.SetToolTip(_nextHit, "Next hit");
        _toolTip.SetToolTip(_nextFile, "Next file of the result");
        _toolTip.SetToolTip(_edit, $"Open the file in {_editor.Name} at the current hit");
        _edit.Click += (_, _) => EditFile();
        _previousHit.Click += (_, _) => MoveHit(-1);
        _nextHit.Click += (_, _) => MoveHit(1);
        _previousFile.Click += (_, _) => MoveFile(-1);
        _nextFile.Click += (_, _) => MoveFile(1);
        // Esc inside the page doesn't reach the form by itself.
        _page.KeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Escape)
            {
                e.Handled = true;
                BeginInvoke(Close);
            }
        };
        // A hit button may have been pressed while the page was loading.
        _page.NavigationCompleted += (_, _) => _ = _page.ExecuteScriptAsync(FileViewHtml.ShowHit(_position.Hit));
        UpdateButtons();
        _pageReady = InitPageAsync(webViewEnvironment);
    }

    /// <summary>Shows file number <paramref name="fileIndex"/> of <paramref name="result"/> at its first hit.</summary>
    public void ShowFile(SearchResult result, int fileIndex)
    {
        _result = result;
        _ = LoadFileAsync(result, new FileViewPosition(fileIndex, result.Files.Count));
    }

    /// <summary>Builds the page again (style sheet changed); the file is not read again.</summary>
    public void ShowAgain()
    {
        if (_content is FileContent content && _pageReady.IsCompletedSuccessfully && _pageReady.Result)
        {
            ShowPage(content);
        }
    }

    private void MoveFile(int step)
    {
        if (_result is SearchResult result)
        {
            _ = LoadFileAsync(result, _position.MoveFile(step));
        }
    }

    private void MoveHit(int step)
    {
        _position = _position.MoveHit(step);
        UpdateButtons();
        _ = _page.ExecuteScriptAsync(FileViewHtml.ShowHit(_position.Hit));
    }

    /// <summary>Opens the file in the external editor at the line of the current hit.</summary>
    private void EditFile()
    {
        if (_content is not FileContent content)
        {
            return;
        }
        try
        {
            string arguments = _editor.ArgumentsFor(content.Path, content.LineOfHit(_position.Hit));
            using Process? process = Process.Start(new ProcessStartInfo(_editor.ProgramPath, arguments) { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            MessageBox.Show(this, $"{_editor.Name} can't be started:\n{ex.Message}", "Edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Reads the file in the background, then shows it; a newer call wins. Never throws.</summary>
    private async Task LoadFileAsync(SearchResult result, FileViewPosition position)
    {
        _loading?.Cancel();
        using CancellationTokenSource loading = new();
        _loading = loading;
        _content = null;
        _position = position;
        string path = result.Files[position.File].Path;
        Text = path;
        _positionText.Text = "Loading …";
        UpdateButtons();
        try
        {
            FileContent content = await Task.Run(() => FileContent.Load(path, result.Query, loading.Token), loading.Token);
            if (await _pageReady && _loading == loading && !IsDisposed)
            {
                _content = content;
                _position = position with { HitCount = content.HitCount };
                ShowPage(content);
                UpdateButtons();
            }
        }
        catch (OperationCanceledException)
        {
            // A newer file is loaded or the window is closed.
        }
        finally
        {
            if (_loading == loading)
            {
                _loading = null;
            }
        }
    }

    /// <summary>Page as text, or through a temporary file when it is too long for that.</summary>
    private void ShowPage(FileContent content)
    {
        string css = ResultCss.Load(_cssFolders, ResultCss.FileViewFileName).Text;
        string html = FileViewHtml.Page(content, css, ResultForm.Background, _position.Hit);
        if (html.Length <= FileViewHtml.MaxDirectLength)
        {
            _page.NavigateToString(html);
            return;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_largePage)!);
            File.WriteAllText(_largePage, html);
            // The query makes the address new, so the same file name is loaded again.
            _page.CoreWebView2.Navigate($"{new Uri(_largePage).AbsoluteUri}?{Environment.TickCount64}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _page.NavigateToString(ResultPageHtml.Hint("File view not possible: " + ex.Message, css, ResultForm.Background));
        }
    }

    private void UpdateButtons()
    {
        _previousFile.Enabled = _position.HasPreviousFile;
        _previousHit.Enabled = _position.HasPreviousHit;
        _nextHit.Enabled = _position.HasNextHit;
        _nextFile.Enabled = _position.HasNextFile;
        _edit.Enabled = _content is { Lines.Count: > 0 };
        if (_content is not null)
        {
            _positionText.Text = _position.Text;
        }
    }

    private async Task<bool> InitPageAsync(Task<CoreWebView2Environment> webViewEnvironment)
    {
        try
        {
            await _page.EnsureCoreWebView2Async(await webViewEnvironment);
            return !IsDisposed;
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            if (!IsDisposed)
            {
                _positionText.Text = "The file view needs the Microsoft Edge WebView2 Runtime.";
            }
            return false;
        }
    }

    private static Button NavigationButton(string text) => new() { Text = text, Width = 44, Height = 27 };

    /// <summary>Stops loading and removes the temporary page.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _loading?.Cancel();
        _toolTip.Dispose();
        try
        {
            File.Delete(_largePage);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only a temporary file; Windows cleans the folder up.
        }
        base.OnFormClosed(e);
    }
}
