using GrepWinUi.App.Help;
using GrepWinUi.Core;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Help;
using GrepWinUi.Core.Replace;
using GrepWinUi.Core.Search;
using static GrepWinUi.App.Search.SearchFormControls;

namespace GrepWinUi.App.Search;

/// <summary>
/// Modal dialog "Replace properties" (Search → Replace): shows the search string, edits the replace string and
/// the replace options of a copy of the result form's query. <see cref="Query"/> holds the edited values after
/// Exit or Replace. The replace itself is done by the caller.
/// </summary>
internal sealed class ReplacePropertiesForm : DialogWithHelp
{
    private const int ComboWidth = 440;

    private readonly SearchQuery _query;
    private readonly TextBox _searchString = new() { Width = ComboWidth, ReadOnly = true };
    private readonly ComboBox _replaceString = TextCombo(ComboWidth);
    private readonly Label _before = PreviewLine();
    private readonly Label _after = PreviewLine();
    private readonly CheckBox _confirmEachFile = Check("Confirm each file");
    private readonly CheckBox _replaceOriginalFile = Check("Replace original file (else: new file \"name.New.ext\")");
    private readonly CheckBox _createBackup = Check("Create backup (\"name.ext.bk!\")");
    private readonly CheckBox _useBackupFolder = Check("Use backup folder");
    private readonly ComboBox _backupFolder = TextCombo(ComboWidth - 40);

    /// <summary>Creates the dialog filled with a copy of <paramref name="query"/>.</summary>
    /// <param name="query">Query of the result form (search string and replace options).</param>
    /// <param name="result">Shown result (its hits are replaced).</param>
    /// <param name="lists">Recent lists (replace strings, backup folders).</param>
    public ReplacePropertiesForm(SearchQuery query, SearchResult result, SearchLists lists)
        : base(HelpSections.Replace)
    {
        _query = query.Copy();

        Text = "Replace properties";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        Button browse = new() { Text = "...", Width = 32, Height = 23 };
        browse.Click += (_, _) => BrowseBackupFolder();
        _replaceOriginalFile.CheckedChanged += (_, _) => UpdateEnabled();
        _createBackup.CheckedChanged += (_, _) => UpdateEnabled();

        FlowLayoutPanel content = Column(
            Caption("Search string (hits of the current result)"),
            _searchString,
            Caption("Replace string"),
            _replaceString,
            Caption(result.Query.RegularExpression
                ? "First line with a hit, before and after ($1, ${name} = group, $0 = hit, $$ = $)"
                : "First line with a hit, before and after"),
            _before,
            _after,
            _confirmEachFile,
            _replaceOriginalFile,
            _createBackup,
            _useBackupFolder,
            DependentRow(_useBackupFolder, _backupFolder, browse),
            Buttons());
        content.Padding = new Padding(10);
        Controls.Add(content);

        _searchString.Text = result.Query.SearchString;
        _replaceString.TextChanged += (_, _) => ShowPreview(result);
        _replaceString.Items.AddRange(SearchQueryText.DropDownItems(_query.ReplaceString, lists.ReplaceStrings.Items, StringComparer.Ordinal)
            .Cast<object>().ToArray());
        _replaceString.Text = _query.ReplaceString;
        _backupFolder.Items.AddRange(SearchQueryText.DropDownItems(_query.BackupFolder, lists.BackupFolders.Items, StringComparer.OrdinalIgnoreCase)
            .Cast<object>().ToArray());
        _backupFolder.Text = _query.BackupFolder;
        _confirmEachFile.Checked = _query.ConfirmEachFile;
        _replaceOriginalFile.Checked = _query.ReplaceOriginalFile;
        _createBackup.Checked = _query.CreateBackup;
        _useBackupFolder.Checked = _query.UseBackupFolder;
        ShowPreview(result);
        UpdateEnabled();
        Shown += (_, _) => _replaceString.Focus();
    }

    /// <summary>Edited query after Exit or Replace.</summary>
    public SearchQuery Query => _query;

    /// <summary>True when the dialog was closed with Replace.</summary>
    public bool ReplaceRequested { get; private set; }

    private void ShowPreview(SearchResult result) => (_before.Text, _after.Text) = ReplacePreview.Of(result, _replaceString.Text);

    /// <summary>One line of the preview: fixed font, cut at the right edge.</summary>
    private static Label PreviewLine() => new()
    {
        Width = ComboWidth,
        Height = 20,
        AutoEllipsis = true,
        UseMnemonic = false,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font(FontFamily.GenericMonospace, 9),
        TextAlign = ContentAlignment.MiddleLeft,
    };

    /// <summary>Backup options only count when the original file is replaced (and a backup is made).</summary>
    private void UpdateEnabled()
    {
        _createBackup.Enabled = _replaceOriginalFile.Checked;
        _useBackupFolder.Enabled = _replaceOriginalFile.Checked && _createBackup.Checked;
    }

    private void BrowseBackupFolder()
    {
        using FolderBrowserDialog dialog = new() { Description = "Backup folder", UseDescriptionForTitle = true };
        if (Directory.Exists(_backupFolder.Text.Trim()))
        {
            dialog.InitialDirectory = _backupFolder.Text.Trim();
        }
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _backupFolder.Text = dialog.SelectedPath;
        }
    }

    /// <summary>Exit keeps the values; Replace (Enter) keeps them and asks the caller to replace; Cancel (Esc) discards.</summary>
    private void Accept(bool replace)
    {
        if (replace && _replaceOriginalFile.Checked && _createBackup.Checked && _useBackupFolder.Checked
            && _backupFolder.Text.Trim().Length == 0)
        {
            MessageBox.Show(this, "Please give a backup folder, or untick \"Use backup folder\".", "Replace not started",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _query.ReplaceString = _replaceString.Text;
        _query.ConfirmEachFile = _confirmEachFile.Checked;
        _query.ReplaceOriginalFile = _replaceOriginalFile.Checked;
        _query.CreateBackup = _createBackup.Checked;
        _query.UseBackupFolder = _useBackupFolder.Checked;
        _query.BackupFolder = _backupFolder.Text.Trim();
        ReplaceRequested = replace;
        DialogResult = DialogResult.OK;
    }

    private FlowLayoutPanel Buttons()
    {
        Button cancel = new() { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        Button replace = new() { Text = "Replace", AutoSize = true };
        Button exit = new() { Text = "Exit", AutoSize = true };
        replace.Click += (_, _) => Accept(replace: true);
        exit.Click += (_, _) => Accept(replace: false);
        CancelButton = cancel;
        AcceptButton = replace;

        FlowLayoutPanel buttons = Row(exit, replace, cancel);
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.AutoSize = false;
        buttons.Size = new Size(ComboWidth + 6, 32);
        buttons.Margin = new Padding(0, 10, 0, 0);
        return buttons;
    }
}
