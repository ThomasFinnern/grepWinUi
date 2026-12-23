using GrepWinUi.Core;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Builds the main menu bar (File, Search, View, Options, Tools, Windows, Help).</summary>
internal static class MainMenu
{
    /// <summary>Name of File → Save search query (enabled only while a result form is active).</summary>
    public const string SaveSearchQueryName = "saveSearchQuery";

    /// <summary>Name of File → Save search result (enabled only while the active result form has a result).</summary>
    public const string SaveSearchResultName = "saveSearchResult";

    /// <summary>Name of File → Save search result as ... (enabled only while the active result form has a result).</summary>
    public const string ExportResultName = "exportResult";

    /// <summary>Name of Search → Select all (enabled only while the active result form has a result).</summary>
    public const string SelectAllName = "selectAll";

    /// <summary>Name of Tools → Copy file/folder names to clipboard (enabled only when files were found).</summary>
    public const string CopyNamesName = "copyNames";

    /// <summary>Name of View → All matches (checked while the active result form shows the lines of all files).</summary>
    public const string AllMatchesName = "allMatches";

    /// <summary>Name of View → Matches in selected file (checked while the active result form shows only these).</summary>
    public const string SelectedFileMatchesName = "selectedFileMatches";

    /// <summary>Name of View → File view (enabled only when files were found).</summary>
    public const string FileViewName = "fileView";

    /// <summary>Name of Tools → Copy search as command line (enabled only with an active result form).</summary>
    public const string CopyCommandLineName = "copyCommandLine";

    /// <summary>Name of Tools → Copy search description to clipboard (enabled only with an active result form).</summary>
    public const string CopyDescriptionName = "copyDescription";

    /// <summary>Name of File → Print result (enabled only while the active result form has a result with files).</summary>
    public const string PrintResultName = "printResult";

    /// <summary>Name of File → Last used search files (filled by the main window when it opens).</summary>
    public const string RecentFilesName = "recentFiles";

    /// <summary>Name of File → Last used search queries (filled by the main window when it opens).</summary>
    public const string RecentQueriesName = "recentQueries";

    /// <summary>Name of File → Close search view (enabled only while a result form is open).</summary>
    public const string CloseSearchName = "closeSearch";

    /// <summary>Name of File → Close All searches (enabled only while a result form is open).</summary>
    public const string CloseAllName = "closeAll";

    /// <summary>Name of File → Close All but this search (enabled only with two or more result forms).</summary>
    public const string CloseOthersName = "closeOthers";

    /// <summary>Name of View → Previous match (enabled only while the active result form shows matches).</summary>
    public const string PreviousMatchName = "previousMatch";

    /// <summary>Name of View → Next match (enabled like <see cref="PreviousMatchName"/>).</summary>
    public const string NextMatchName = "nextMatch";

    /// <summary>Name of View → Previous File (enabled only while the active result form has a result with files).</summary>
    public const string PreviousFileName = "previousFile";

    /// <summary>Name of View → Next file (enabled like <see cref="PreviousFileName"/>).</summary>
    public const string NextFileName = "nextFile";

    /// <summary>Name of Search → Search in Files (enabled only while the active result form has a result).</summary>
    public const string SearchInFilesName = "searchInFiles";

    /// <summary>Name of Search → Replace (enabled only while the active result form has a result with files).</summary>
    public const string ReplaceName = "replace";

    /// <summary>Name of Search → Cancel Search (enabled only while the active result form searches).</summary>
    public const string CancelSearchName = "cancelSearch";

    /// <summary>Creates the menu bar. Items without a handler in <paramref name="actions"/> are marked with "*".</summary>
    public static MenuStrip Create(MainMenuActions actions)
    {
        ToolStripMenuItem windowsMenu = Menu("&Windows",
            Item("Cascade", onClick: () => actions.ArrangeWindows(MdiLayout.Cascade)),
            Item("Tile horizontal", onClick: () => actions.ArrangeWindows(MdiLayout.TileHorizontal)),
            Item("Tile vertical", onClick: () => actions.ArrangeWindows(MdiLayout.TileVertical)),
            Item("Arrange Icons", onClick: () => actions.ArrangeWindows(MdiLayout.ArrangeIcons)));

        ToolStripMenuItem helpMenu = Menu("&Help",
            Item("Help", Keys.F1, actions.ShowHelp),
            Item("RegEx Info", onClick: actions.ShowRegexInfo),
            Item("Report a problem ...", onClick: actions.ReportProblem),
            Separator(),
            Item("Info...", onClick: actions.ShowInfo));
        helpMenu.Alignment = ToolStripItemAlignment.Right;

        MenuStrip menuStrip = new();
        menuStrip.Items.AddRange(new ToolStripItem[]
        {
            CreateFileMenu(actions),
            CreateSearchMenu(actions),
            CreateViewMenu(actions),
            CreateOptionsMenu(actions),
            CreateToolsMenu(actions),
            windowsMenu,
            helpMenu,
        });
        menuStrip.MdiWindowListItem = windowsMenu;
        menuStrip.ItemAdded += (_, e) => HideWindowIcon(e.Item);
        return menuStrip;
    }

    private static ToolStripMenuItem CreateFileMenu(MainMenuActions actions) => Menu("&File",
        Item("New search query", Keys.Control | Keys.N, actions.NewSearch),
        Item("Open search query", Keys.Control | Keys.O, actions.OpenSearchQuery),
        Item("Load search query", onClick: actions.LoadSearchQuery),
        Named(Item("Save search query", Keys.Alt | Keys.S, actions.SaveSearchQuery), SaveSearchQueryName),
        Named(Item("Close search view", Keys.Control | Keys.W, () => actions.CloseSearches(CloseScope.Active)), CloseSearchName),
        Named(Item("Close All searches", Keys.Control | Keys.Shift | Keys.W, () => actions.CloseSearches(CloseScope.All)), CloseAllName),
        Named(Item("Close All but this search", onClick: () => actions.CloseSearches(CloseScope.AllButActive)), CloseOthersName),
        Separator(),
        Item("Open search result", onClick: actions.OpenSearchResult),
        Named(Item("Save search result", Keys.Control | Keys.S, actions.SaveSearchResult), SaveSearchResultName),
        Named(Menu("Save search result as ...",
            Item("Save as text", onClick: () => actions.ExportResult(ResultExportKind.Text)),
            Item("Save file list html", onClick: () => actions.ExportResult(ResultExportKind.FileListHtml)),
            Item("Save matching lines html", onClick: () => actions.ExportResult(ResultExportKind.MatchingLinesHtml)),
            Item("Save as pdf", onClick: () => actions.ExportResult(ResultExportKind.Pdf))), ExportResultName),
        Separator(),
        Named(Item("Print result...", Keys.Control | Keys.P, actions.PrintResult), PrintResultName),
        Separator(),
        Named(Menu("Last used search queries", EmptyListItem()), RecentQueriesName),
        Named(Menu("Last used search files", EmptyListItem()), RecentFilesName),
        Separator(),
        Item("Exit", onClick: actions.ExitApp));

    private static ToolStripMenuItem CreateSearchMenu(MainMenuActions actions) => Menu("&Search",
        Item("Search", Keys.Control | Keys.F, actions.EditSearch),
        WithSecondKey(Item("Restart search", Keys.F5, actions.RestartSearch), Keys.Alt | Keys.R, "F5, Alt+R"),
        Named(Item("Search in Files", Keys.Control | Keys.Shift | Keys.F, actions.SearchInFiles), SearchInFilesName),
        Separator(),
        Named(Item("Replace", Keys.Control | Keys.H, actions.Replace), ReplaceName),
        Separator(),
        Named(Item("Select all", Keys.Control | Keys.A, actions.SelectAll), SelectAllName),
        Named(Item("&Cancel Search", onClick: actions.CancelSearch), CancelSearchName));

    private static ToolStripMenuItem CreateViewMenu(MainMenuActions actions) => Menu("&View",
        Named(Item("All matches", onClick: () => actions.ShowOnlySelectedFile(false)), AllMatchesName),
        Named(Item("Matches in selected file", onClick: () => actions.ShowOnlySelectedFile(true)), SelectedFileMatchesName),
        Named(Item("File view", Keys.F4, actions.OpenFileView), FileViewName),
        Separator(),
        Named(Item("Previous match", Keys.Shift | Keys.F3, () => actions.MoveMatch(-1)), PreviousMatchName),
        Named(Item("Next match", Keys.F3, () => actions.MoveMatch(1)), NextMatchName),
        Separator(),
        Named(Item("Previous File", Keys.Control | Keys.Shift | Keys.F3, () => actions.MoveFile(-1)), PreviousFileName),
        Named(Item("Next file", Keys.Control | Keys.F3, () => actions.MoveFile(1)), NextFileName));

    private static ToolStripMenuItem CreateOptionsMenu(MainMenuActions actions) => Menu("&Options",
        Item("Settings", onClick: actions.OpenSettings),
        Separator(),
        Item("Search string token", onClick: actions.EditSearchStringTokens),
        Item("File name token", onClick: actions.EditFileNameTokens),
        Item("Folder name token", onClick: actions.EditFolderNameTokens),
        Separator(),
        Item("Command line search parameters", onClick: actions.ShowCommandLineParameters));

    private static ToolStripMenuItem CreateToolsMenu(MainMenuActions actions) => Menu("&Tools",
        Item("Test search string ...", onClick: actions.TestSearchString),
        Named(Item("Copy file/folder names to clipboard ...", onClick: actions.CopyNames), CopyNamesName),
        Named(Item("Copy search description to clipboard", onClick: actions.CopySearchDescription), CopyDescriptionName),
        Named(Item("Copy search as command line ...", onClick: actions.CopyCommandLine), CopyCommandLineName));

    /// <summary>
    /// A maximized MDI child adds its window icon (system menu) at the left of the menu bar: an item without text.
    /// It is hidden, also when WinForms shows it again for another child; minimize / restore / close at the right stay.
    /// </summary>
    private static void HideWindowIcon(ToolStripItem? item)
    {
        if (item is not ToolStripMenuItem { Alignment: ToolStripItemAlignment.Left } icon || !string.IsNullOrEmpty(icon.Text))
        {
            return;
        }
        icon.Available = false;
        icon.AvailableChanged += (_, _) =>
        {
            if (icon.Available)
            {
                icon.Available = false;
            }
        };
    }

    /// <summary>Menu or submenu that only holds other items (no own function, so no "*").</summary>
    private static ToolStripMenuItem Menu(string text, params ToolStripItem[] items)
    {
        ToolStripMenuItem menu = new(text);
        menu.DropDownItems.AddRange(items);
        return menu;
    }

    /// <summary>Menu item; without <paramref name="onClick"/> it gets the "*" (no function yet).</summary>
    private static ToolStripMenuItem Item(string text, Keys shortcut = Keys.None, Action? onClick = null)
    {
        ToolStripMenuItem item = new(MenuText.Display(text, isImplemented: onClick is not null)) { ShortcutKeys = shortcut };
        if (onClick is not null)
        {
            item.Click += (_, _) => onClick();
        }
        return item;
    }

    /// <summary>
    /// The implemented menu item with shortcut (or second key) <paramref name="keys"/>, or null. It may be greyed out
    /// (<c>PerformClick</c> then does nothing), so its key doesn't do something else in the pane, e.g. Ctrl+S = save page.
    /// Used for keys the menu doesn't get by itself (e.g. pressed inside a WebView2 pane).
    /// Items marked with "*" (no function yet) are skipped so their keys stay with the pane.
    /// </summary>
    public static ToolStripMenuItem? FindShortcut(MenuStrip menu, Keys keys) =>
        keys == Keys.None ? null : FindShortcut(menu.Items, keys);

    private static ToolStripMenuItem? FindShortcut(ToolStripItemCollection items, Keys keys)
    {
        foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>())
        {
            if ((item.ShortcutKeys == keys || item.Tag is Keys second && second == keys) && !item.Text!.StartsWith(MenuText.NotImplementedMarker, StringComparison.Ordinal))
            {
                return item;
            }
            if (FindShortcut(item.DropDownItems, keys) is ToolStripMenuItem found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>Second key of an item (WinForms knows only one): kept in <c>Tag</c>, handled by <c>MainForm.ProcessCmdKey</c>.</summary>
    private static ToolStripMenuItem WithSecondKey(ToolStripMenuItem item, Keys second, string shownKeys)
    {
        item.Tag = second;
        item.ShortcutKeyDisplayString = shownKeys;
        return item;
    }

    /// <summary>Sets the item's name so the main window can find it (e.g. to enable or disable it).</summary>
    private static ToolStripMenuItem Named(ToolStripMenuItem item, string name)
    {
        item.Name = name;
        return item;
    }

    /// <summary>Disabled placeholder so an empty "last used" list still shows its submenu arrow.</summary>
    public static ToolStripMenuItem EmptyListItem() => new("(empty)") { Enabled = false };

    private static ToolStripSeparator Separator() => new();
}

/// <summary>Handlers for implemented menu items.</summary>
/// <param name="OpenSettings">Options → Settings.</param>
/// <param name="ExitApp">File → Exit.</param>
/// <param name="NewSearch">File → New search query: opens a new result form and its search properties.</param>
/// <param name="EditSearch">Search → Search: search properties of the active result form.</param>
/// <param name="RestartSearch">Search → Restart search: the active form searches again without dialog.</param>
/// <param name="SearchInFiles">Search → Search in Files: dialog with "Only in files of current result" ticked.</param>
/// <param name="Replace">Search → Replace: replace dialog, then replace in the files of the active form's result.</param>
/// <param name="OpenSearchQuery">File → Open search query: query file in a new result form.</param>
/// <param name="LoadSearchQuery">File → Load search query: query file replaces the active form's query.</param>
/// <param name="SaveSearchQuery">File → Save search query: active form's query to a file.</param>
/// <param name="OpenSearchResult">File → Open search result: result file in a new result form.</param>
/// <param name="SaveSearchResult">File → Save search result: active form's result to a file.</param>
/// <param name="ExportResult">File → Save search result as ...: active form's result as text, HTML or PDF.</param>
/// <param name="SelectAll">Search → Select all: the active form's focused input field or last used pane.</param>
/// <param name="CopyNames">Tools → Copy file/folder names to clipboard: names of the active form's found files.</param>
/// <param name="ShowHelp">Help → Help: the README as page.</param>
/// <param name="ShowRegexInfo">Help → RegEx Info: reference of regular expressions.</param>
/// <param name="ShowInfo">Help → Info...: versions and license.</param>
/// <param name="TestSearchString">Tools → Test search string: hits in a sample text.</param>
/// <param name="ShowOnlySelectedFile">View → Matches in selected file (true) or All matches (false) in the active form.</param>
/// <param name="OpenFileView">View → File view: selected file of the active form.</param>
/// <param name="CopySearchDescription">Tools → Copy search description to clipboard.</param>
/// <param name="CopyCommandLine">Tools → Copy search as command line: window with the line.</param>
/// <param name="ReportProblem">Help → Report a problem: page of the project in the browser.</param>
/// <param name="PrintResult">File → Print result: file list and matching lines of the active form's result.</param>
/// <param name="CloseSearches">File → Close search view / Close All searches / Close All but this search.</param>
/// <param name="MoveMatch">View → Next match (1) / Previous match (-1).</param>
/// <param name="MoveFile">View → Next file (1) / Previous File (-1).</param>
/// <param name="CancelSearch">Search → Cancel Search: stops the active form's running search.</param>
/// <param name="EditSearchStringTokens">Options → Search string token: edit the search string list.</param>
/// <param name="EditFileNameTokens">Options → File name token: edit the file names list.</param>
/// <param name="EditFolderNameTokens">Options → Folder name token: edit the folder names list.</param>
/// <param name="ShowCommandLineParameters">Options → Command line search parameters: list of all options and commands.</param>
/// <param name="ArrangeWindows">Windows → Cascade / Tile / Arrange Icons.</param>
internal sealed record MainMenuActions(
    Action OpenSettings,
    Action ExitApp,
    Action NewSearch,
    Action EditSearch,
    Action RestartSearch,
    Action SearchInFiles,
    Action Replace,
    Action OpenSearchQuery,
    Action LoadSearchQuery,
    Action SaveSearchQuery,
    Action OpenSearchResult,
    Action SaveSearchResult,
    Action<ResultExportKind> ExportResult,
    Action SelectAll,
    Action CopyNames,
    Action ShowHelp,
    Action ShowRegexInfo,
    Action ShowInfo,
    Action TestSearchString,
    Action<bool> ShowOnlySelectedFile,
    Action OpenFileView,
    Action CopySearchDescription,
    Action CopyCommandLine,
    Action ReportProblem,
    Action PrintResult,
    Action<CloseScope> CloseSearches,
    Action<int> MoveMatch,
    Action<int> MoveFile,
    Action CancelSearch,
    Action EditSearchStringTokens,
    Action EditFileNameTokens,
    Action EditFolderNameTokens,
    Action ShowCommandLineParameters,
    Action<MdiLayout> ArrangeWindows);
