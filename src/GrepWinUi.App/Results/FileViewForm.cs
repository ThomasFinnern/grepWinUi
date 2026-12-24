using GrepWinUi.Core.Help;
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
    private readonly Label _positionText = new() { AutoSize = true, Margin = new Padding(12, 9, 12, 0) };
    private readonly ToolTip _toolTip = new();
    private readonly StorageFolders _cssFolders;
    private readonly Func<ExternalEditor> _editor;
    private readonly Action<Form, string> _showHelp;
    private readonly Task<bool> _pageReady;
    private readonly PageLoader _loader = new("FileView");
    private CancellationTokenSource? _loading;
    private SearchResult? _result;
    private FileContent? _content;
    private FileViewPosition _position = new(0, 0);

    /// <summary>Creates the window; <see cref="ShowFile"/> fills it.</summary>
    /// <param name="webViewEnvironment">Shared WebView2 environment.</param>
    /// <param name="cssFolders">User and defaults folder of the style sheets.</param>
    /// <param name="editor">Gives the editor of the settings.</param>
    /// <param name="showHelp">Opens the help from a window at a section.</param>
    public FileViewForm(Task<CoreWebView2Environment> webViewEnvironment, StorageFolders cssFolders, Func<ExternalEditor> editor,
        Action<Form, string> showHelp)
    {
        _showHelp = showHelp;
        _editor = editor;
        _cssFolders = cssFolders;
        Text = "File view";
        Icon = AppIcon.Shared;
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

        _toolTip.SetToolTip(_previousFile, "Previous file of the result (Ctrl+Shift+F3)");
        _toolTip.SetToolTip(_previousHit, "Previous hit, also in the previous file (Shift+F3)");
        _toolTip.SetToolTip(_nextHit, "Next hit, also in the next file (F3)");
        _toolTip.SetToolTip(_nextFile, "Next file of the result (Ctrl+F3)");
        _edit.Click += (_, _) => EditFile();
        _previousHit.Click += (_, _) => MoveHit(-1);
        _nextHit.Click += (_, _) => MoveHit(1);
        _previousFile.Click += (_, _) => MoveFile(-1);
        _nextFile.Click += (_, _) => MoveFile(1);
        // Keys pressed inside the page don't reach the window by themselves.
        _page.KeyDown += (_, e) =>
        {
            if ((e.KeyData == Keys.Escape ? Close : KeyAction(e.KeyData)) is Action action)
            {
                e.Handled = true;
                BeginInvoke(action);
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
        // The settings may name another editor now.
        UpdateButtons();
        if (_content is FileContent content && _pageReady.IsCompletedSuccessfully && _pageReady.Result)
        {
            ShowPage(content);
        }
    }

    private void MoveFile(int step)
    {
        if (_result is SearchResult result && (step > 0 ? _position.HasNextFile : _position.HasPreviousFile))
        {
            _ = LoadFileAsync(result, _position.MoveFile(step));
        }
    }

    /// <summary>Next / previous hit, at the end / start of the file in the next / previous file; nothing while a file is loaded.</summary>
    private void MoveHit(int step)
    {
        if (_content is null || _result is not SearchResult result)
        {
            return;
        }
        FileViewPosition target = _position.StepHit(step);
        if (target.File != _position.File)
        {
            _ = LoadFileAsync(result, target);
            return;
        }
        _position = target;
        UpdateButtons();
        _ = _page.ExecuteScriptAsync(FileViewHtml.ShowHit(_position.Hit));
    }

    /// <summary>Opens the file in the external editor at the line of the current hit.</summary>
    private void EditFile()
    {
        if (_content is FileContent content)
        {
            EditorStarter.Open(this, _editor(), content.Path, content.LineOfHit(_position.Hit));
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
                _position = position.WithHits(content.HitCount);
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
        string html = FileViewHtml.Page(content, css, ResultForm.Background, _position.Hit,
            _result is SearchResult result ? LineParts.ForDisplay(result.Query) : null);
        if (_loader.Show(_page, html) is string problem)
        {
            _page.NavigateToString(ResultPageHtml.Hint("File view not possible: " + problem, css, ResultForm.Background));
        }
    }

    private void UpdateButtons()
    {
        _toolTip.SetToolTip(_edit, $"Open the file in {_editor().Name} at the current hit");
        _previousFile.Enabled = _position.HasPreviousFile;
        _previousHit.Enabled = _content is not null && _position.CanStepBack;
        _nextHit.Enabled = _content is not null && _position.CanStepOn;
        _nextFile.Enabled = _position.HasNextFile;
        // An editor can't open a file inside a ZIP file.
        _edit.Enabled = _content is { Lines.Count: > 0 } content && !ZipFiles.IsInside(content.Path);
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

    /// <summary>Ctrl+N: File → New search query of the main window, which comes to the front; the file view stays open.</summary>
    private void StartNewSearch()
    {
        if (Owner is { MainMenuStrip: MenuStrip menu } main && MainMenu.FindShortcut(menu, Keys.Control | Keys.N) is ToolStripMenuItem item)
        {
            main.Activate();
            item.PerformClick();
        }
    }

    /// <summary>
    /// Keys of the window, as in the main window: Ctrl+W closes the file view, Ctrl+N starts a new search,
    /// F3 / Shift+F3 next / previous hit, Ctrl+F3 / Ctrl+Shift+F3 next / previous file, F1 help about results. Null for other keys.
    /// </summary>
    private Action? KeyAction(Keys keys) => keys switch
    {
        Keys.Control | Keys.W => Close,
        Keys.Control | Keys.N => StartNewSearch,
        Keys.F1 => () => _showHelp(this, HelpSections.Results),
        Keys.F3 => () => MoveHit(1),
        Keys.Shift | Keys.F3 => () => MoveHit(-1),
        Keys.Control | Keys.F3 => () => MoveFile(1),
        Keys.Control | Keys.Shift | Keys.F3 => () => MoveFile(-1),
        _ => null,
    };

    /// <summary>Runs <see cref="KeyAction"/> for a key pressed on a button.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (KeyAction(keyData) is Action action)
        {
            BeginInvoke(action);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Stops loading and removes the temporary page.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _loading?.Cancel();
        _toolTip.Dispose();
        _loader.Dispose();
        base.OnFormClosed(e);
    }
}
