using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;
using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using SaveAndLoad;

namespace GrepWinUi.App.Results;

/// <summary>
/// Search result window (MDI child): header line with view options, file list pane on top,
/// matching lines pane below. The pages are built in Core (<see cref="ResultPageHtml"/>) with the
/// pane style sheets (<see cref="ResultCss"/>), read again for every page so CSS edits show on the next search.
/// </summary>
internal sealed partial class ResultForm : Form
{
    private readonly WebView2 _fileListPane = Pane();
    private readonly WebView2 _matchingLinesPane = Pane();
    private readonly Task<CoreWebView2Environment> _webViewEnvironment;
    private readonly ViewOptionsBar _optionsBar = new();
    private readonly int _number;
    private readonly StorageFolders _cssFolders;
    private readonly PageLoader _fileListLoader = new("FileList");
    private readonly PageLoader _matchingLinesLoader = new("MatchingLines");
    private FileViewForm? _fileView;
    private readonly Func<ExternalEditor> _editor;
    private readonly Action<Form, string> _showHelp;
    private bool _allLines;
    private int _linesPageNumber;
    private Task<bool> _panesReady = Task.FromResult(false);
    private CancellationTokenSource? _search;
    private CancellationTokenSource? _replace;
    private readonly System.Windows.Forms.Timer _statusTimer = new() { Interval = 250 };
    private Action? _updateRunningStatus;

    /// <summary>Creates a result form.</summary>
    /// <param name="query">Own search query of this form.</param>
    /// <param name="viewOptions">Own copy of the view options (taken from the config).</param>
    /// <param name="webViewEnvironment">Shared WebView2 environment (user data in the user profile).</param>
    /// <param name="number">Running number, shown in front of the title.</param>
    /// <param name="cssFolders">User and defaults folder of the pane style sheets.</param>
    /// <param name="editor">Gives the editor of the settings.</param>
    /// <param name="showHelp">Opens the help from a window at a section (F1 in the file view).</param>
    public ResultForm(SearchQuery query, ResultViewOptions viewOptions, Task<CoreWebView2Environment> webViewEnvironment,
        int number, StorageFolders cssFolders, Func<ExternalEditor> editor, Action<Form, string> showHelp)
    {
        _editor = editor;
        _showHelp = showHelp;
        _cssFolders = cssFolders;
        Query = query;
        ViewOptions = viewOptions;
        _webViewEnvironment = webViewEnvironment;
        _number = number;

        UpdateTitle();
        Size = new Size(900, 600);
        _optionsBar.Bind(ViewOptions);

        SplitContainer panes = new()
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            BorderStyle = BorderStyle.Fixed3D,
        };
        panes.Panel1.Controls.Add(_fileListPane);
        panes.Panel2.Controls.Add(_matchingLinesPane);

        Controls.Add(panes);
        Controls.Add(_optionsBar);

        _fileListPane.KeyDown += OnPaneKeyDown;
        _matchingLinesPane.KeyDown += OnPaneKeyDown;
        Load += (_, _) => _panesReady = InitPanesAsync();
        _statusTimer.Tick += (_, _) => _updateRunningStatus?.Invoke();
        _optionsBar.ViewChanged += (_, _) =>
        {
            _ = ShowMatchingLinesAgainAsync();
            // File contents on / off: Next match is possible or not.
            ResultChanged?.Invoke(this, EventArgs.Empty);
        };
        _fileListPane.WebMessageReceived += OnFileListMessage;
        _matchingLinesPane.WebMessageReceived += OnMatchingLinesMessage;
    }

    /// <summary>Button "Show all" above the matching lines: shows all lines of this result (until the next search).</summary>
    private void OnMatchingLinesMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (ResultPageScript.IsShowAll(e.WebMessageAsJson))
        {
            _allLines = true;
            _ = ShowMatchingLinesAgainAsync();
        }
    }

    /// <summary>
    /// A click on a file in the file list (reported by the page script, <see cref="ResultPageScript"/>):
    /// the matching lines pane scrolls to that file's lines. A double click opens the file view.
    /// </summary>
    private void OnFileListMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (ResultPageScript.ParseFileClick(e.WebMessageAsJson) is int index && _matchingLinesPane.CoreWebView2 is not null)
        {
            MoveTo(new ResultPosition(index), markFile: false);
        }
        else if (ResultPageScript.ParseFileOpen(e.WebMessageAsJson) is int fileIndex)
        {
            // Run after the WebView2 event has returned: a new window with its own WebView2 opens.
            BeginInvoke(() => OpenFileView(fileIndex));
        }
    }

    /// <summary>
    /// Right click on a file in the file list: menu with File view, Edit and the copy entries instead of the
    /// browser's menu (which stays beside the rows).
    /// </summary>
    private async void OnFileListMenu(object? sender, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        // The menu opens when the deferral is completed.
        using CoreWebView2Deferral deferral = e.GetDeferral();
        try
        {
            string json = await _fileListPane.ExecuteScriptAsync(ResultPageScript.GetMenuFile);
            if (ResultPageScript.ParseMenuFile(json) is not int index || Result is not SearchResult result || index >= result.Files.Count)
            {
                return;
            }

            FileResult file = result.Files[index];
            CoreWebView2Environment environment = _fileListPane.CoreWebView2.Environment;
            void Add(string label, Action action, bool enabled = true)
            {
                CoreWebView2ContextMenuItem item = environment.CreateContextMenuItem(label, null, CoreWebView2ContextMenuItemKind.Command);
                item.IsEnabled = enabled;
                // Run after the WebView2 event has returned: the action may open a window.
                item.CustomItemSelected += (_, _) => BeginInvoke(action);
                e.MenuItems.Add(item);
            }
            void AddSeparator() =>
                e.MenuItems.Add(environment.CreateContextMenuItem("", null, CoreWebView2ContextMenuItemKind.Separator));

            e.MenuItems.Clear();
            Add("File view", () => OpenFileView(index));
            ExternalEditor editor = _editor();
            Add($"Edit ({editor.Name})", () => EditorStarter.Open(this, editor, file.Path, file.FirstLineNumber()),
                enabled: !ZipFiles.IsInside(file.Path));
            AddSeparator();
            foreach (FileCopyEntry entry in FileCopyEntry.All)
            {
                Add(entry.Label, () => ClipboardText.Copy(this, entry.TextOf(file.Path)));
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            // The form was closed meanwhile: no menu.
        }
    }

    /// <summary>
    /// Shows file number <paramref name="index"/> of the result in the file view of this form (one window per
    /// result form, used again for the next file).
    /// </summary>
    private void OpenFileView(int index)
    {
        if (Result is not SearchResult result || index >= result.Files.Count)
        {
            return;
        }
        if (_fileView is null || _fileView.IsDisposed)
        {
            _fileView = new FileViewForm(_webViewEnvironment, _cssFolders, _editor, _showHelp);
            _fileView.Show(MdiParent);
        }
        _fileView.ShowFile(result, index);
        _fileView.Activate();
    }

    /// <summary>
    /// Shortcut keys pressed inside a WebView2 pane don't reach the main menu by themselves
    /// (the browser would e.g. open its own find bar on Ctrl+F). A key that belongs to a working
    /// menu item makes this form the active one and runs the item (nothing when greyed out); Esc stops a running
    /// search (not a replace); other keys stay with the pane.
    /// </summary>
    private void OnPaneKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.Escape && IsSearching)
        {
            e.Handled = true;
            CancelSearch();
            return;
        }
        if (MdiParent?.MainMenuStrip is not MenuStrip menu || MainMenu.FindShortcut(menu, e.KeyData) is not ToolStripMenuItem item)
        {
            return;
        }

        e.Handled = true;
        // Run after the WebView2 key event has returned: the item may open a modal dialog.
        BeginInvoke(() =>
        {
            Activate();
            item.PerformClick();
        });
    }

    /// <summary>Search query of this form.</summary>
    public SearchQuery Query { get; private set; }

    /// <summary>View options of this form (independent copy of the config values); the header line edits them.</summary>
    public ResultViewOptions ViewOptions { get; private set; }

    /// <summary>
    /// Takes over the edited query and view options (from the search properties dialog); a shown result is
    /// shown again when the lines before / after changed.
    /// </summary>
    public void ApplySearch(SearchQuery query, ResultViewOptions viewOptions)
    {
        bool linesChanged = viewOptions.ShowLinesBefore != ViewOptions.ShowLinesBefore
            || viewOptions.ShowLinesAfter != ViewOptions.ShowLinesAfter;
        Query = query;
        ViewOptions = viewOptions;
        _optionsBar.Bind(ViewOptions);
        UpdateTitle();
        if (linesChanged)
        {
            _ = ShowMatchingLinesAgainAsync();
        }
    }

    /// <summary>
    /// Header line or dialog changed the view: builds the matching lines pane again from the shown result,
    /// without searching (nothing while searching or without a result). All lines of a large result are built in the
    /// background; a page that is no longer wanted by then is dropped.
    /// </summary>
    private async Task ShowMatchingLinesAgainAsync()
    {
        if (Result is not SearchResult result || IsSearching || !await _panesReady || IsDisposed)
        {
            return;
        }
        _stops = null;
        int number = ++_linesPageNumber;
        string page;
        int? onlyFile = OnlySelectedFile && result.Files.Count > 0 ? Math.Max(0, _position.File) : null;
        if (onlyFile is int file ? result.Files[file].Lines.Count > ResultPageHtml.MaxLines : _allLines)
        {
            _pageFile = onlyFile;
            ShowPage(_matchingLinesLoader, _matchingLinesPane, ResultCss.MatchingLinesFileName,
                HintPage(ResultCss.MatchingLinesFileName, "Loading all lines …"));
            ResultViewOptions view = ViewOptions with { };
            string css = Css(ResultCss.MatchingLinesFileName);
            string background = Background;
            page = await Task.Run(() => ResultPageHtml.MatchingLines(result, view, css, background, allLines: true, onlyFile));
            if (number != _linesPageNumber || !ReferenceEquals(result, Result) || IsDisposed)
            {
                return;
            }
        }
        else
        {
            page = MatchingLinesPage(result);
        }
        ShowPage(_matchingLinesLoader, _matchingLinesPane, ResultCss.MatchingLinesFileName, page);
    }

    /// <summary>
    /// Style sheets changed (Settings "… CSS"): builds both panes again from the shown result, without searching
    /// (nothing while searching or without a result), also the open file view.
    /// </summary>
    public async Task ShowPagesAgainAsync()
    {
        _fileView?.ShowAgain();
        if (Result is not SearchResult result || IsSearching || !await _panesReady || IsDisposed)
        {
            return;
        }
        ShowPage(_fileListLoader, _fileListPane, ResultCss.FileListFileName, FileListPage(result));
        await ShowMatchingLinesAgainAsync();
    }

    private void UpdateTitle() => Text = $"[{_number}] {SearchQueryText.Title(Query)}";

    /// <summary>Result pane; background like the pages (no grey flash before the page is shown).</summary>
    private static WebView2 Pane() => new() { Dock = DockStyle.Fill, DefaultBackgroundColor = SystemColors.Window };

    /// <summary>
    /// Runs the search of <see cref="Query"/> in the background and shows the result in both panes.
    /// A running search of this form is cancelled first. Never throws (problems are shown in the panes).
    /// While it runs, <see cref="Status"/> is updated from the progress reports and every 250 ms (time).
    /// </summary>
    /// With "Only in files of current result" only the files of <see cref="Result"/> are read (<see cref="SearchScope"/>).
    /// <param name="showFileNames">Settings "Show file names in status bar": Info shows the file being read.</param>
    public async Task RunSearchAsync(bool showFileNames)
    {
        if (IsReplacing)
        {
            // The replace works on the files of the shown result; search after it has finished.
            return;
        }
        _search?.Cancel();
        using CancellationTokenSource search = new();
        _search = search;
        SearchQuery query = Query;
        SearchScope scope = SearchScope.Of(query, Result);
        Stopwatch time = Stopwatch.StartNew();
        SearchProgress? lastProgress = null;
        void UpdateRunningStatus()
        {
            if (_search == search)
            {
                SetStatus(SearchStatus.Running(query, lastProgress, time.Elapsed, showFileNames));
            }
        }
        // Created on the UI thread, so the reports arrive on the UI thread.
        Progress<SearchProgress> progress = new(report =>
        {
            lastProgress = report;
            UpdateRunningStatus();
        });
        _updateRunningStatus = UpdateRunningStatus;
        _statusTimer.Start();
        SetResult(null);
        UpdateRunningStatus();
        string where = scope.OnlyFiles is null ? $"'{Query.FolderName}'" : "the files of the previous result";
        await ShowPagesAsync(
            HintPage(ResultCss.FileListFileName, $"Searching '{Query.SearchString}' in {where} …"),
            HintPage(ResultCss.MatchingLinesFileName, ""));

        string fileList;
        string matchingLines;
        SearchResult? result = null;
        SearchStatus endStatus;
        try
        {
            KeepLines keep = new(ViewOptions.KeepLinesBefore, ViewOptions.KeepLinesAfter);
            result = await SearchEngine.RunAsync(query, progress, search.Token, keep, scope.OnlyFiles);
            if (scope.Problem is string problem)
            {
                result = result with { Problems = [problem, .. result.Problems] };
            }
            fileList = FileListPage(result);
            matchingLines = MatchingLinesPage(result);
            endStatus = SearchStatus.Done(result);
        }
        catch (Exception ex)
        {
            // Unexpected error in the background search: show it instead of losing it.
            fileList = HintPage(ResultCss.FileListFileName, "Search failed: " + ex.Message);
            matchingLines = HintPage(ResultCss.MatchingLinesFileName, "");
            endStatus = SearchStatus.Failed(query, ex.Message, time.Elapsed);
        }

        if (_search == search)
        {
            _search = null;
            StopStatusTimer();
            SetStatus(endStatus);
            SetResult(result);
            await ShowPagesAsync(fileList, matchingLines);
        }
    }

    /// <summary>True while a search of this form runs.</summary>
    public bool IsSearching => _search is not null;

    /// <summary>True while a replace in the files of this form's result runs.</summary>
    public bool IsReplacing => _replace is not null;

    /// <summary>
    /// Search → Cancel Search: stops the running search of this form (the panes then show what was
    /// found until then, marked as cancelled) or its running replace (after the current file).
    /// Does nothing when nothing runs.
    /// </summary>
    public void CancelSearch()
    {
        _search?.Cancel();
        _replace?.Cancel();
    }

    /// <summary>
    /// Search → Replace: replaces the stored hits of <see cref="Result"/> with the replace options of
    /// <paramref name="query"/> in the background (<see cref="Replacer.ReplaceAll"/>); the status bar shows the
    /// progress, <see cref="CancelSearch"/> stops after the current file. The result and the panes stay as they
    /// are (no new search). <paramref name="confirm"/> is called on a background thread ("Confirm each file").
    /// Null when there is no result or a search or replace runs.
    /// </summary>
    public async Task<ReplaceReport?> RunReplaceAsync(SearchQuery query, Func<FileResult, ReplaceAnswer> confirm)
    {
        if (Result is not SearchResult result || IsSearching || IsReplacing)
        {
            return null;
        }

        using CancellationTokenSource replace = new();
        _replace = replace;
        ResultChanged?.Invoke(this, EventArgs.Empty);
        IReadOnlyList<FileResult> files = result.Files;
        SearchQuery options = query.Copy();
        Stopwatch time = Stopwatch.StartNew();
        int done = 0;
        void UpdateRunningStatus() => SetStatus(ReplaceText.Running(result.Query.SearchString, done, files, time.Elapsed));
        Progress<int> progress = new(count =>
        {
            done = count;
            UpdateRunningStatus();
        });
        _updateRunningStatus = UpdateRunningStatus;
        _statusTimer.Start();
        UpdateRunningStatus();
        try
        {
            ReplaceReport report = await Task.Run(() => Replacer.ReplaceAll(files, options, confirm, replace.Token, progress, result.Query));
            SetStatus(ReplaceText.Done(report, files.Count, time.Elapsed));
            return report;
        }
        finally
        {
            _replace = null;
            StopStatusTimer();
            if (!IsDisposed)
            {
                ResultChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Last finished (or loaded) search result of this form; null before the first one or while searching.</summary>
    public SearchResult? Result { get; private set; }

    /// <summary>
    /// Raised when <see cref="Result"/> or <see cref="IsSearching"/> changes
    /// (e.g. to enable File → Save search result and Search → Cancel Search).
    /// </summary>
    public event EventHandler? ResultChanged;

    /// <summary>Status bar texts of this form (shown by the main window while this form is active).</summary>
    public SearchStatus Status { get; private set; } = SearchStatus.Idle;

    /// <summary>Raised when <see cref="Status"/> changes.</summary>
    public event EventHandler? StatusChanged;

    private void SetStatus(SearchStatus status)
    {
        if (status != Status)
        {
            Status = status;
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Status of "Save search result as ..."; not while a search or replace shows its progress.</summary>
    public void ShowSaveStatus(Func<SearchStatus, string, SearchStatus> status, string text)
    {
        if (!IsDisposed && !IsSearching && !IsReplacing)
        {
            SetStatus(status(Status, text));
        }
    }

    private void StopStatusTimer()
    {
        _statusTimer.Stop();
        _updateRunningStatus = null;
    }

    /// <summary>Shows a saved result (File → Open search result) without searching; a running search is cancelled.</summary>
    public async Task ShowResultAsync(SearchResult result)
    {
        _search?.Cancel();
        _search = null;
        StopStatusTimer();
        SetStatus(SearchStatus.Done(result));
        SetResult(result);
        await ShowPagesAsync(FileListPage(result), MatchingLinesPage(result));
    }

    private void SetResult(SearchResult? result)
    {
        Result = result;
        _allLines = false;
        _stops = null;
        _position = WithSelectedFile(result, new ResultPosition());
        ResultChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Asks before closing stops a running replace, also when the program is closed (not when Windows shuts down).
    /// "No" keeps the window (and the program) open; a running search is stopped without a question.
    /// </summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel && IsReplacing && e.CloseReason is not (CloseReason.WindowsShutDown or CloseReason.TaskManagerClosing)
            && MessageBox.Show(this, ReplaceText.CloseQuestion(Query.SearchString), "Replace",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            e.Cancel = true;
        }
    }

    /// <summary>Stops a running search of this form when it is closed.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _search?.Cancel();
        _replace?.Cancel();
        _fileView?.Close();
        StopStatusTimer();
        _statusTimer.Dispose();
        _fileListLoader.Dispose();
        _matchingLinesLoader.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Windows window color (normally white) as HTML color, used when the CSS sets no background.</summary>
    internal static string Background
    {
        get
        {
            Color color = SystemColors.Window;
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }

    private string FileListPage(SearchResult result) =>
        ResultPageHtml.FileList(result, Css(ResultCss.FileListFileName), Background);

    private string MatchingLinesPage(SearchResult result)
    {
        _pageFile = OnlySelectedFile && result.Files.Count > 0 ? Math.Max(0, _position.File) : null;
        return ResultPageHtml.MatchingLines(result, ViewOptions, Css(ResultCss.MatchingLinesFileName), Background, onlyFile: _pageFile);
    }

    private string HintPage(string cssFileName, string text) => ResultPageHtml.Hint(text, Css(cssFileName), Background);

    /// <summary>CSS text of a pane (user file → defaults file → built-in; a file that can't be read is skipped).</summary>
    private string Css(string fileName) => ResultCss.Load(_cssFolders, fileName).Text;

    /// <summary>Starts both WebView2 panes and shows a hint until the first search.</summary>
    private async Task<bool> InitPanesAsync()
    {
        try
        {
            CoreWebView2Environment environment = await _webViewEnvironment;
            await _fileListPane.EnsureCoreWebView2Async(environment);
            _fileListPane.CoreWebView2.ContextMenuRequested += OnFileListMenu;
            await _matchingLinesPane.EnsureCoreWebView2Async(environment);
            _matchingLinesPane.NavigationCompleted += (_, _) => ShowPosition();
            _fileListPane.NavigationCompleted += (_, _) => MarkFile();
            _fileListPane.NavigateToString(HintPage(ResultCss.FileListFileName, "No search yet: Search → Search (Ctrl+F), then Start search."));
            _matchingLinesPane.NavigateToString(HintPage(ResultCss.MatchingLinesFileName, ""));
            return true;
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            MessageBox.Show(this, "The result view needs the Microsoft Edge WebView2 Runtime.\n\n" + ex.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    /// <summary>Shows both pages once the panes are ready (nothing when WebView2 is missing or the form is closed).</summary>
    private async Task ShowPagesAsync(string fileList, string matchingLines)
    {
        if (!await _panesReady || IsDisposed)
        {
            return;
        }
        ShowPage(_fileListLoader, _fileListPane, ResultCss.FileListFileName, fileList);
        ShowPage(_matchingLinesLoader, _matchingLinesPane, ResultCss.MatchingLinesFileName, matchingLines);
    }

    /// <summary>Shows a page of any length in a pane; when that fails, the reason is shown there and in the status bar.</summary>
    private void ShowPage(PageLoader loader, WebView2 pane, string cssFileName, string html)
    {
        if (loader.Show(pane, html) is string problem)
        {
            pane.NavigateToString(HintPage(cssFileName, "The result can't be shown: " + problem));
            SetStatus(Status.NotShown(problem));
        }
    }
}
