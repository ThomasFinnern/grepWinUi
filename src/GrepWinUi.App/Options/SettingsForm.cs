using GrepWinUi.App.Help;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.Help;
using GrepWinUi.Core.Search;
using SaveAndLoad;

namespace GrepWinUi.App.Options;

/// <summary>Dialog to edit the user settings. Works on a copy; <see cref="Result"/> is set on Save.</summary>
internal sealed class SettingsForm : DialogWithHelp
{
    private readonly OptionsPage[] _pages;
    private readonly ListBox _pageList = new() { Dock = DockStyle.Left, Width = 180, IntegralHeight = false };
    private readonly Label _pageTitle = new() { Dock = DockStyle.Top, Height = 28, Font = new Font(SystemFonts.MessageBoxFont!, FontStyle.Bold) };
    private readonly Panel _pageHost = new() { Dock = DockStyle.Fill };
    private readonly AppConfig _edited;

    /// <summary>Creates the dialog for a copy of <paramref name="config"/>.</summary>
    /// <param name="config">Settings to edit (a copy is edited).</param>
    /// <param name="cssFolders">User and defaults folder of the result pane style sheets (pages "… CSS").</param>
    public SettingsForm(AppConfig config, StorageFolders cssFolders)
        : base(HelpSections.Settings)
    {
        _edited = config.Copy();
        _pages =
        [
            new ResultViewPage(),
            new WhileSearchingPage(),
            new OnStartPage(),
            new EditorPage(),
            new TokenListPage("Search string token", config => config.SearchStringTokens),
            new TokenListPage("File name token", config => config.FileNameTokens),
            new TokenListPage("Folder name token", config => config.FolderNameTokens),
            new CssPage("File list CSS", ResultCss.FileListFileName, cssFolders),
            new CssPage("Matching lines CSS", ResultCss.MatchingLinesFileName, cssFolders),
            new CssPage("File view CSS", ResultCss.FileViewFileName, cssFolders),
        ];

        Text = "Settings";
        Icon = AppIcon.Shared;
        Size = new Size(800, 560);
        MinimumSize = new Size(620, 460);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;

        Button save = new() { Text = "Save", AutoSize = true };
        Button cancel = new() { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => OnSave();
        AcceptButton = save;
        CancelButton = cancel;

        FlowLayoutPanel buttons = new()
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(8),
        };
        buttons.Controls.AddRange([cancel, save]);

        Panel right = new() { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 8, 8) };
        right.Controls.Add(_pageHost);
        right.Controls.Add(_pageTitle);

        Controls.Add(right);
        Controls.Add(_pageList);
        Controls.Add(buttons);

        foreach (OptionsPage page in _pages)
        {
            page.LoadFrom(_edited);
            page.Dock = DockStyle.Fill;
            _pageList.Items.Add(page.Title);
        }
        _pageList.SelectedIndexChanged += (_, _) => ShowPage(_pages[_pageList.SelectedIndex]);
        _pageList.SelectedIndex = 0;
    }

    /// <summary>The edited settings after Save, else null.</summary>
    public AppConfig? Result { get; private set; }

    private void ShowPage(OptionsPage page)
    {
        _pageTitle.Text = page.Title;
        _pageHost.Controls.Clear();
        _pageHost.Controls.Add(page);
    }

    /// <summary>
    /// Save: settings into the result copy, files of the pages (style sheets) to disk. A file that can't be
    /// saved is reported and the dialog stays open, so no edit is lost.
    /// </summary>
    private void OnSave()
    {
        for (int index = 0; index < _pages.Length; index++)
        {
            if (_pages[index].Check() is string problem)
            {
                _pageList.SelectedIndex = index;
                MessageBox.Show(this, problem, "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        foreach (OptionsPage page in _pages)
        {
            page.SaveTo(_edited);
        }
        List<string> problems = [.. _pages.Select(page => page.SaveFiles()).OfType<string>()];
        if (problems.Count > 0)
        {
            MessageBox.Show(this, string.Join("\n\n", problems), "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Result = _edited;
        DialogResult = DialogResult.OK;
    }
}
