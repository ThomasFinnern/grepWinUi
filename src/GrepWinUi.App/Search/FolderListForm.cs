using GrepWinUi.App.Help;
using GrepWinUi.Core.Help;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Search;

/// <summary>
/// Folder window ("..." button of "Folder name"): one folder per row with a tick (searched), the path and a button
/// for the folder dialog. The current folders come first, then the last used ones (<see cref="FolderRow"/>), then
/// always one empty row. Missing folders are red; folders can be dropped from Explorer.
/// </summary>
internal sealed class FolderListForm : DialogWithHelp
{
    private readonly TableLayoutPanel _table = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 8, 8, 0) };
    private readonly List<Row> _rows = [];

    /// <summary>Controls of one row.</summary>
    private sealed record Row(CheckBox Searched, TextBox Folder);

    /// <summary>Creates the window.</summary>
    /// <param name="folderNames">Current "Folder name" text.</param>
    /// <param name="recentTexts">Entries of the folder name dropdown, newest first.</param>
    public FolderListForm(string folderNames, IEnumerable<string> recentTexts)
        : base(HelpSections.FilesAndFolders)
    {
        Text = "Folders to search";
        Icon = AppIcon.Shared;
        Size = new Size(680, 460);
        MinimumSize = new Size(420, 240);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;

        _table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foreach (FolderRow row in FolderRow.Create(folderNames, recentTexts))
        {
            AddRow(row);
        }
        AddRow(new FolderRow("", false));

        Button ok = new() { Text = "OK", Width = 80, Height = 27 };
        ok.Click += (_, _) => Accept();
        Button cancel = new() { Text = "Cancel", Width = 80, Height = 27, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;
        FlowLayoutPanel buttons = new()
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
        };
        buttons.Controls.AddRange([cancel, ok]);
        Label info = new()
        {
            Text = "Ticked folders are searched. Folders can be dropped here from Explorer.",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
        };

        _scroll.Controls.Add(_table);
        Controls.Add(_scroll);
        Controls.Add(info);
        Controls.Add(buttons);
        EnableDrop(this, null);
    }

    /// <summary>"Folder name" text after OK.</summary>
    public string FolderNames { get; private set; } = "";

    private Row AddRow(FolderRow content)
    {
        CheckBox searched = new() { AutoSize = true, Anchor = AnchorStyles.Left, Checked = content.IsSearched, TabStop = false };
        TextBox folder = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right, Text = content.Path };
        Button browse = new() { Text = "...", Width = 32, Height = 23 };
        Row row = new(searched, folder);
        folder.TextChanged += (_, _) => OnFolderChanged(row);
        browse.Click += (_, _) => Browse(row);
        EnableDrop(folder, row);

        int index = _rows.Count;
        _rows.Add(row);
        _table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _table.Controls.Add(searched, 0, index);
        _table.Controls.Add(folder, 1, index);
        _table.Controls.Add(browse, 2, index);
        _ = ShowMissingAsync(folder);
        return row;
    }

    /// <summary>Filling the empty last row ticks it and adds a new empty one.</summary>
    private void OnFolderChanged(Row row)
    {
        if (row == _rows[^1] && row.Folder.Text.Length > 0)
        {
            row.Searched.Checked = true;
            AddRow(new FolderRow("", false));
        }
        _ = ShowMissingAsync(row.Folder);
    }

    /// <summary>Red text for a missing folder; checked in the background (a network folder may answer slowly).</summary>
    private static async Task ShowMissingAsync(TextBox folder)
    {
        string text = folder.Text;
        string path = FolderRow.Clean(text);
        bool missing = path.Length > 0 && !await Task.Run(() => Directory.Exists(path));
        if (!folder.IsDisposed && folder.Text == text)
        {
            folder.ForeColor = missing ? Color.Red : SystemColors.WindowText;
        }
    }

    private void Browse(Row row)
    {
        using FolderBrowserDialog dialog = new() { Description = "Folder to search", UseDescriptionForTitle = true };
        // Starts in the row's folder or its parent; an empty row uses the last ticked folder.
        string start = FolderRow.Clean(row.Folder.Text);
        if (start.Length == 0)
        {
            start = FolderRow.Clean(_rows.LastOrDefault(other => other.Searched.Checked && other.Folder.Text.Length > 0)?.Folder.Text ?? "");
        }
        while (!string.IsNullOrEmpty(start) && !Directory.Exists(start))
        {
            start = Path.GetDirectoryName(start) ?? "";
        }
        dialog.InitialDirectory = start;
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            row.Folder.Text = dialog.SelectedPath;
            row.Searched.Checked = true;
        }
    }

    /// <summary>Accepts folders (or files: their folder) dropped on <paramref name="control"/>.</summary>
    /// <param name="control">The window or a path input.</param>
    /// <param name="target">Row that takes the first folder; null = the empty row.</param>
    private void EnableDrop(Control control, Row? target)
    {
        control.AllowDrop = true;
        control.DragEnter += (_, e) =>
            e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        control.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
            {
                TakeFolders(paths, target);
            }
        };
    }

    private void TakeFolders(IReadOnlyList<string> paths, Row? target)
    {
        foreach (string folder in paths.Select(path => File.Exists(path) ? Path.GetDirectoryName(path) ?? path : path).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            Row row = target ?? _rows[^1];
            row.Folder.Text = folder;
            row.Searched.Checked = true;
            target = null;
        }
    }

    private void Accept()
    {
        string folderNames = FolderRow.Combine(_rows.Select(row => new FolderRow(row.Folder.Text, row.Searched.Checked)));
        if (folderNames.Length == 0)
        {
            MessageBox.Show(this, "No folder is ticked.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        FolderNames = folderNames;
        DialogResult = DialogResult.OK;
    }
}
