using GrepWinUi.App.Options;
using GrepWinUi.App.Results;
using GrepWinUi.App.Search;
using GrepWinUi.Core;
using CommandLine;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.AppData.Session;
using GrepWinUi.Core.Search;
using Microsoft.Web.WebView2.Core;
using RecentLists;
using SaveAndLoad;

namespace GrepWinUi.App;

/// <summary>Main application window: MDI container for the search result forms.</summary>
public sealed partial class MainForm : Form
{
    private readonly ObjectStore _store;
    private readonly SearchLists _lists;
    private readonly LastUsedFiles _lastUsed;
    private readonly RecentFilesList _recentFiles;
    private readonly CommandLineResult<AppCommandLine>? _commandLine;
    private readonly ToolStripItem _saveQueryItem;
    private readonly ToolStripItem _saveResultItem;
    private readonly ToolStripItem _exportResultItem;
    private readonly ToolStripItem _selectAllItem;
    private readonly ToolStripItem _copyNamesItem;
    private readonly ToolStripItem _printResultItem;
    private readonly ToolStripItem[] _matchItems;
    private readonly ToolStripItem[] _fileItems;
    private readonly ToolStripMenuItem _allMatchesItem;
    private readonly ToolStripMenuItem _selectedFileMatchesItem;
    private readonly ToolStripItem[] _copySearchItems;
    private readonly ToolStripItem _closeItem;
    private readonly ToolStripItem _closeAllItem;
    private readonly ToolStripItem _closeOthersItem;
    private readonly ToolStripItem _cancelSearchItem;
    private readonly ToolStripItem _searchInFilesItem;
    private readonly ToolStripItem _replaceItem;
    private readonly MainStatusBar _statusBar = new();
    private Task<CoreWebView2Environment>? _webViewEnvironment;
    private int _resultFormCount;

    /// <summary>Creates the main window with its menu bar and status bar.</summary>
    /// <param name="config">Loaded user settings.</param>
    /// <param name="lists">Loaded recent lists of the search form.</param>
    /// <param name="lastUsed">Last used files (start folders of the file dialogs).</param>
    /// <param name="recentFiles">File → Last used search files.</param>
    /// <param name="store">Store used to save the settings, lists and last used files.</param>
    /// <param name="commandLine">Parsed command line without errors; null without one (or when it had errors).</param>
    public MainForm(AppConfig config, SearchLists lists, LastUsedFiles lastUsed, RecentFilesList recentFiles, ObjectStore store,
        CommandLineResult<AppCommandLine>? commandLine = null)
    {
        _commandLine = commandLine;
        Config = config;
        _lists = lists;
        _lastUsed = lastUsed;
        _recentFiles = recentFiles;
        _store = store;

        Version version = typeof(MainForm).Assembly.GetName().Version ?? new Version(0, 0, 0);
        Text = AppInfo.MainWindowTitle(version);
        Icon = AppIcon.Shared;
        Size = new Size(1000, 750);
        StartPosition = FormStartPosition.CenterScreen;
        IsMdiContainer = true;

        MenuStrip menuStrip = MainMenu.Create(new MainMenuActions(
            OpenSettings, ExitApp, NewSearch, EditSearch, RestartSearch, SearchInFiles, Replace, OpenSearchQuery, LoadSearchQuery, SaveSearchQuery,
            OpenSearchResult, SaveSearchResult, kind => _ = ExportResultAsync(kind), SelectAll, CopyNames, ShowHelp, ShowRegexInfo, ShowInfo, TestSearchString,
            only => (ActiveMdiChild as ResultForm)?.ShowOnlySelectedFile(only), () => (ActiveMdiChild as ResultForm)?.OpenSelectedFile(),
            CopySearchDescription, CopyCommandLine, ReportProblem, PrintResult, CloseSearches,
            step => (ActiveMdiChild as ResultForm)?.MoveMatch(step), step => (ActiveMdiChild as ResultForm)?.MoveFile(step), CancelSearch,
            EditSearchStringTokens, EditFileNameTokens, EditFolderNameTokens, ShowCommandLineParameters, LayoutMdi));
        MainMenuStrip = menuStrip;
        Controls.Add(menuStrip);
        Controls.Add(_statusBar);

        _saveQueryItem = menuStrip.Items.Find(MainMenu.SaveSearchQueryName, searchAllChildren: true).Single();
        _saveResultItem = menuStrip.Items.Find(MainMenu.SaveSearchResultName, searchAllChildren: true).Single();
        _exportResultItem = menuStrip.Items.Find(MainMenu.ExportResultName, searchAllChildren: true).Single();
        _selectAllItem = menuStrip.Items.Find(MainMenu.SelectAllName, searchAllChildren: true).Single();
        _copyNamesItem = menuStrip.Items.Find(MainMenu.CopyNamesName, searchAllChildren: true).Single();
        _printResultItem = menuStrip.Items.Find(MainMenu.PrintResultName, searchAllChildren: true).Single();
        ToolStripItem[] Find(params string[] names) => [.. names.Select(name => menuStrip.Items.Find(name, searchAllChildren: true).Single())];
        _matchItems = Find(MainMenu.PreviousMatchName, MainMenu.NextMatchName);
        _fileItems = Find(MainMenu.PreviousFileName, MainMenu.NextFileName, MainMenu.FileViewName);
        _allMatchesItem = (ToolStripMenuItem)Find(MainMenu.AllMatchesName)[0];
        _selectedFileMatchesItem = (ToolStripMenuItem)Find(MainMenu.SelectedFileMatchesName)[0];
        _copySearchItems = Find(MainMenu.CopyDescriptionName, MainMenu.CopyCommandLineName);
        _closeItem = menuStrip.Items.Find(MainMenu.CloseSearchName, searchAllChildren: true).Single();
        _closeAllItem = menuStrip.Items.Find(MainMenu.CloseAllName, searchAllChildren: true).Single();
        _closeOthersItem = menuStrip.Items.Find(MainMenu.CloseOthersName, searchAllChildren: true).Single();
        _cancelSearchItem = menuStrip.Items.Find(MainMenu.CancelSearchName, searchAllChildren: true).Single();
        _searchInFilesItem = menuStrip.Items.Find(MainMenu.SearchInFilesName, searchAllChildren: true).Single();
        _replaceItem = menuStrip.Items.Find(MainMenu.ReplaceName, searchAllChildren: true).Single();
        ToolStripMenuItem recentFilesMenu = (ToolStripMenuItem)menuStrip.Items.Find(MainMenu.RecentFilesName, searchAllChildren: true).Single();
        recentFilesMenu.DropDownOpening += (_, _) => FillRecentFilesMenu(recentFilesMenu);
        ToolStripMenuItem recentQueriesMenu = (ToolStripMenuItem)menuStrip.Items.Find(MainMenu.RecentQueriesName, searchAllChildren: true).Single();
        recentQueriesMenu.DropDownOpening += (_, _) => FillRecentQueriesMenu(recentQueriesMenu);
        UpdateMenuState();
        MdiChildActivate += (_, _) =>
        {
            UpdateMenuState();
            UpdateStatusBar();
        };
        Shown += (_, _) => OnFirstShown();
    }

    /// <summary>Keys the menu bar doesn't handle itself: Esc stops the running search, second keys of menu items (Alt+R).</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && ActiveMdiChild is ResultForm { IsSearching: true } form)
        {
            form.CancelSearch();
            return true;
        }
        if (base.ProcessCmdKey(ref msg, keyData))
        {
            return true;
        }
        if (MainMenuStrip is MenuStrip menu && MainMenu.FindShortcut(menu, keyData) is { Enabled: true } item)
        {
            item.PerformClick();
            return true;
        }
        return false;
    }

    /// <summary>Items that need an active result form (or its result) are greyed out without one.</summary>
    private void UpdateMenuState()
    {
        _saveQueryItem.Enabled = ActiveMdiChild is ResultForm;
        _saveResultItem.Enabled = ActiveMdiChild is ResultForm { Result: not null };
        _exportResultItem.Enabled = ActiveMdiChild is ResultForm { Result: not null };
        _selectAllItem.Enabled = ActiveMdiChild is ResultForm { Result: not null };
        _copyNamesItem.Enabled = ActiveMdiChild is ResultForm { Result.Files.Count: > 0 };
        _printResultItem.Enabled = ActiveMdiChild is ResultForm { Result.Files.Count: > 0 };
        _cancelSearchItem.Enabled = ActiveMdiChild is ResultForm form && (form.IsSearching || form.IsReplacing);
        _replaceItem.Enabled = ActiveMdiChild is ResultForm { Result.Files.Count: > 0, IsSearching: false, IsReplacing: false };
        _searchInFilesItem.Enabled = ActiveMdiChild is ResultForm { Result.Files.Count: > 0 };
        Array.ForEach(_matchItems, item => item.Enabled = ActiveMdiChild is ResultForm { HasMatches: true });
        Array.ForEach(_fileItems, item => item.Enabled = ActiveMdiChild is ResultForm { Result.Files.Count: > 0 });
        ResultForm? active = ActiveMdiChild as ResultForm;
        Array.ForEach(_copySearchItems, item => item.Enabled = active is not null);
        _allMatchesItem.Enabled = _selectedFileMatchesItem.Enabled = active is not null;
        _allMatchesItem.Checked = active is { OnlySelectedFile: false };
        _selectedFileMatchesItem.Checked = active is { OnlySelectedFile: true };
        UpdateCloseItems();
    }

    /// <summary>Status bar shows the status of the active result form; without one all fields are empty.</summary>
    private void UpdateStatusBar() =>
        _statusBar.ShowStatus((ActiveMdiChild as ResultForm)?.Status ?? SearchStatus.Idle);

    /// <summary>
    /// Program start: reopens the result forms of the last exit (<see cref="ReopenLastSearches"/>); nothing
    /// reopened: a new result form with the newest past query. Then, by <see cref="StartActions.Decide"/>:
    /// Settings "Repeat last search" runs the search of the active form at once; else the search properties
    /// dialog opens (for a reopened form only with "Open search form").
    /// </summary>
    private void OnFirstShown()
    {
        if (MdiChildren.Length > 0)
        {
            return;
        }

        bool hasWork = _commandLine is not null && CommandLineMapping.HasWork(_commandLine);
        bool? reopenOption = null;
        if (_commandLine is not null)
        {
            CommandLineTarget start = NewCommandLineTarget();
            CommandLineMapping.ApplyTo(_commandLine.Options, start);
            reopenOption = start.Reopen;
        }
        (bool all, bool activeOnly) = CommandLineMapping.Reopen(reopenOption, hasWork, Config);
        ResultForm? reopened = ReopenLastSearches(all, activeOnly);
        if (hasWork)
        {
            // The command line decides what opens; runs in the background, shows its own problems.
            _ = RunCommandLineAsync(_commandLine!);
            return;
        }

        ResultForm active = reopened ?? CreateResultForm(_lists.StartQuery(Config));
        switch (StartActions.Decide(Config, reopened is not null, active.Query.SearchString))
        {
            case StartAction.Search:
                // Runs in the background; RunSearchAsync shows its own problems and never throws.
                _ = active.RunSearchAsync(Config.ShowFileNamesWhileSearching);
                break;
            case StartAction.OpenDialog:
                ShowSearchProperties(active);
                break;
        }
    }

    /// <summary>User settings; new result forms start with a copy of <see cref="AppConfig.ResultView"/>.</summary>
    internal AppConfig Config { get; private set; }

    /// <summary>
    /// File → New search query: opens a new result form with the newest past query (or the defaults)
    /// and a copy of the view settings, then its search properties dialog.
    /// </summary>
    private void NewSearch() => OpenResultForm(_lists.StartQuery(Config));

    /// <summary>New result form with <paramref name="query"/> and a copy of the view settings, then its search properties dialog.</summary>
    private void OpenResultForm(SearchQuery query) => ShowSearchProperties(CreateResultForm(query));

    /// <summary>New, shown result form with <paramref name="query"/> and a copy of <paramref name="view"/> (default: the view settings).</summary>
    private ResultForm CreateResultForm(SearchQuery query, ResultViewOptions? view = null)
    {
        _resultFormCount++;
        ResultForm form = new(query, (view ?? Config.ResultView) with { }, WebViewEnvironment(), _resultFormCount, _store.Folders,
            () => ExternalEditor.For(Config.Editor, File.Exists))
        {
            MdiParent = this,
            Icon = Icon,
        };
        form.FormClosed += (_, _) => BeginInvoke(() =>
        {
            UpdateMenuState();
            UpdateStatusBar();
        });
        form.ResultChanged += (_, _) => UpdateMenuState();
        form.StatusChanged += (_, _) =>
        {
            if (ActiveMdiChild == form)
            {
                UpdateStatusBar();
            }
        };
        form.Show();
        return form;
    }

    /// <summary>
    /// File → Open search query: a query file opens in a new result form with its search properties dialog
    /// (a form that already shows the same search is used instead: <see cref="OpenQuery"/>).
    /// </summary>
    private void OpenSearchQuery()
    {
        if (ReadQueryFile("Open search query") is SearchQuery query)
        {
            OpenQuery(query);
        }
    }

    /// <summary>
    /// Opens <paramref name="query"/> with its search properties dialog: in the result form that already shows
    /// the same search (<see cref="SearchQueryComparer"/>; it gets the query and keeps its result, a running
    /// search is stopped), else in a new result form.
    /// </summary>
    private void OpenQuery(SearchQuery query)
    {
        if (FormWithSameSearch(query) is ResultForm form)
        {
            form.CancelSearch();
            form.ApplySearch(query, form.ViewOptions);
            form.Activate();
            ShowSearchProperties(form);
        }
        else
        {
            OpenResultForm(query);
        }
    }

    /// <summary>The open result form that shows the same search as <paramref name="query"/>, or null.</summary>
    private ResultForm? FormWithSameSearch(SearchQuery query) =>
        SearchQueryComparer.FindSame(MdiChildren.OfType<ResultForm>(), form => form.Query, query);

    /// <summary>
    /// File → Load search query: a query file replaces the query of the active result form
    /// (its line counts stay), then its search properties dialog. Without an active form: like Open.
    /// </summary>
    private void LoadSearchQuery()
    {
        if (ReadQueryFile("Load search query") is not SearchQuery query)
        {
            return;
        }

        if (ActiveMdiChild is ResultForm form)
        {
            form.ApplySearch(query, form.ViewOptions);
            ShowSearchProperties(form);
        }
        else
        {
            OpenResultForm(query);
        }
    }

    /// <summary>File → Save search query (only with an active result form): its query to a file.</summary>
    private void SaveSearchQuery()
    {
        if (ActiveMdiChild is not ResultForm form)
        {
            return;
        }

        using SaveFileDialog dialog = new()
        {
            Title = "Save search query",
            Filter = SearchQueryFile.DialogFilter,
            DefaultExt = SearchQueryFile.Extension,
            InitialDirectory = FileDialogFolder(),
            FileName = "SearchQuery" + SearchQueryFile.Extension,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            SearchQueryFile.Save(form.Query, dialog.FileName);
            RememberQueryFile(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Search query not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Asks for a query file and reads it; null when cancelled or the file can't be read (warning shown).</summary>
    private SearchQuery? ReadQueryFile(string title)
    {
        using OpenFileDialog dialog = new()
        {
            Title = title,
            Filter = SearchQueryFile.DialogFilter,
            InitialDirectory = FileDialogFolder(),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return null;
        }

        try
        {
            SearchQuery query = SearchQueryFile.Load(dialog.FileName);
            RememberQueryFile(dialog.FileName);
            return query;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Search query not loaded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }
    }

    /// <summary>
    /// Start folder of the file dialogs: folder of the last saved / opened / loaded file,
    /// at the beginning the app's user folder (%AppData%\GrepWinUi, created if missing).
    /// </summary>
    private string FileDialogFolder()
    {
        string appFolder = _store.Folders.UserFolder;
        try
        {
            Directory.CreateDirectory(appFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The dialog then starts in its own default folder.
        }
        return _lastUsed.FileDialogFolder(appFolder);
    }

    /// <summary>Remembers the query file as last used, puts it on top of the recent files and saves both.</summary>
    private void RememberQueryFile(string path)
    {
        _lastUsed.RememberSearchQueryFile(path);
        SaveLastUsed();
        AddRecentFile(path);
    }

    /// <summary>Saves <c>LastUsed.json</c> (problems are ignored: only a start folder is lost).</summary>
    private void SaveLastUsed()
    {
        try
        {
            _store.Save(_lastUsed);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only the start folder of the next file dialog is lost.
        }
    }

    /// <summary>Search → Cancel Search: stops the running search of the active result form.</summary>
    private void CancelSearch() => (ActiveMdiChild as ResultForm)?.CancelSearch();

    /// <summary>Search → Search: search properties of the active result form; without one a new result form.</summary>
    private void EditSearch()
    {
        if (ActiveMdiChild is ResultForm form)
        {
            ShowSearchProperties(form);
        }
        else
        {
            NewSearch();
        }
    }

    /// <summary>
    /// Search → Restart search (F5, Alt+R): the active result form searches its query again at once, without the
    /// dialog (past queries unchanged); without one like File → New search query.
    /// </summary>
    private void RestartSearch()
    {
        if (ActiveMdiChild is ResultForm form)
        {
            // Runs in the background; RunSearchAsync shows its own problems and never throws.
            _ = form.RunSearchAsync(Config.ShowFileNamesWhileSearching);
        }
        else
        {
            NewSearch();
        }
    }

    /// <summary>
    /// Search → Search in Files (only when the active result form has a result with files): its search
    /// properties dialog with "Only in files of current result" ticked (kept only on Exit / Start search).
    /// </summary>
    private void SearchInFiles()
    {
        if (ActiveMdiChild is ResultForm { Result.Files.Count: > 0 } form)
        {
            SearchQuery query = form.Query.Copy();
            query.OnlyInFilesOfCurrentResult = true;
            ShowSearchProperties(form, query);
        }
    }

    /// <summary>
    /// Search properties dialog, modal over <paramref name="form"/>, filled with its query (or
    /// <paramref name="startQuery"/>) and line counts. Exit / Start search: the form takes over the edited values,
    /// the lists remember them and are saved (Start search also remembers the whole query and starts the search).
    /// Cancel changes nothing. Ctrl+N: like Exit, then a new search with its own dialog. F1: help, the dialog stays open.
    /// </summary>
    private void ShowSearchProperties(ResultForm form, SearchQuery? startQuery = null)
    {
        using SearchPropertiesForm dialog = new(startQuery ?? form.Query, form.ViewOptions, _lists, Config);
        dialog.HelpRequested += (_, e) =>
        {
            e.Handled = true;
            ShowSearchHelp(dialog);
        };
        if (dialog.ShowDialog(form) != DialogResult.OK)
        {
            return;
        }

        form.ApplySearch(dialog.Query, dialog.ViewOptions);
        _lists.Remember(dialog.Query, asPastQuery: dialog.StartSearchRequested);
        try
        {
            _lists.Save(_store);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Search lists not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        if (dialog.StartSearchRequested)
        {
            // Runs in the background; RunSearchAsync shows its own problems and never throws.
            _ = form.RunSearchAsync(Config.ShowFileNamesWhileSearching);
        }
        else if (dialog.NewSearchRequested)
        {
            // After this dialog is gone: the new search opens the next one.
            BeginInvoke(NewSearch);
        }
    }

    /// <summary>
    /// Shared WebView2 environment, created on first use. Its cache lives in
    /// %LocalAppData%\GrepWinUi\WebView2 (default would be next to the exe: needs admin rights).
    /// </summary>
    private Task<CoreWebView2Environment> WebViewEnvironment() =>
        _webViewEnvironment ??= CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppInfo.ProductName,
                "WebView2"));

    /// <summary>File → Exit: closes the main window and ends the program.</summary>
    private void ExitApp() => Close();

    /// <summary>Options → Search string token: edit the search string list and its settings.</summary>
    private void EditSearchStringTokens() => EditTokenList(
        "Search string token", _lists.SearchStrings, StringComparer.Ordinal,
        config => config.SearchStringTokens, (config, options) => config.SearchStringTokens = options);

    /// <summary>Options → File name token: edit the file names list and its settings.</summary>
    private void EditFileNameTokens() => EditTokenList(
        "File name token", _lists.FileNames, StringComparer.OrdinalIgnoreCase,
        config => config.FileNameTokens, (config, options) => config.FileNameTokens = options);

    /// <summary>Options → Folder name token: edit the folder names list and its settings.</summary>
    private void EditFolderNameTokens() => EditTokenList(
        "Folder name token", _lists.FolderNames, StringComparer.OrdinalIgnoreCase,
        config => config.FolderNameTokens, (config, options) => config.FolderNameTokens = options);

    /// <summary>
    /// Token list dialog: edit a list (fixed entries ticked) and its four list settings.
    /// Exit stores the settings in <c>Config.json</c> (same values as in Settings), replaces the list
    /// and saves the lists; Cancel changes nothing.
    /// </summary>
    private void EditTokenList(
        string title,
        PinnedRecentList<string> list,
        StringComparer comparer,
        Func<AppConfig, TokenListOptions> getOptions,
        Action<AppConfig, TokenListOptions> setOptions)
    {
        TokenListOptions options = getOptions(Config);
        using TokenListForm dialog = new(
            title,
            list.EditRows(options.PreFixedCount, options.FirstFixedCount),
            comparer,
            options);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Rows is null || dialog.Options is null)
        {
            return;
        }

        AppConfig changed = Config.Copy();
        setOptions(changed, dialog.Options);
        try
        {
            _store.Save(changed);
            Config = changed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Settings not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _lists.ApplySettings(Config);
        list.ReplaceAll(dialog.Rows);
        try
        {
            _lists.Save(_store);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Search lists not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Options → Settings: edit and save the settings.</summary>
    private void OpenSettings()
    {
        using SettingsForm dialog = new(Config, _store.Folders);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is null)
        {
            return;
        }
        try
        {
            _store.Save(dialog.Result);
            Config = dialog.Result;
            _lists.ApplySettings(Config);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Settings not saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        foreach (ResultForm form in MdiChildren.OfType<ResultForm>())
        {
            // Shows changed style sheets and the new editor at once.
            _ = form.ShowPagesAgainAsync();
        }
    }
}
