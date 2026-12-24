using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Results;

/// <summary>Tools → Copy file/folder names to clipboard: kind of names, preview, copy button. Stays open after copying.</summary>
internal sealed class CopyNamesForm : Form
{
    private readonly IReadOnlyList<string> _paths;
    private readonly CheckBox _duplicates = new() { Text = "Show duplicates", AutoSize = true };
    private readonly CheckBox _wordWrap = new() { Text = "Word wrap", AutoSize = true };
    private readonly Label _count = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly TextBox _names = new()
    {
        Multiline = true,
        ReadOnly = true,
        WordWrap = false,
        ScrollBars = ScrollBars.Both,
        BackColor = SystemColors.Window,
        Dock = DockStyle.Fill,
    };
    private FileNameKind _kind = FileNameKind.Name;

    /// <summary>Creates the window for the found files.</summary>
    /// <param name="paths">Full paths in the order of the file list.</param>
    public CopyNamesForm(IReadOnlyList<string> paths)
    {
        _paths = paths;
        Text = "Copy file/folder names to clipboard";
        Icon = AppIcon.Shared;
        Size = new Size(640, 480);
        MinimumSize = new Size(420, 320);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _duplicates.CheckedChanged += (_, _) => ShowNames();
        _wordWrap.CheckedChanged += (_, _) => _names.WordWrap = _wordWrap.Checked;
        Controls.Add(Body());
        ShowNames();
    }

    private void ShowNames()
    {
        IReadOnlyList<string> names = FileNameList.Create(_paths, _kind, _duplicates.Checked);
        _names.Text = string.Join(Environment.NewLine, names);
        _count.Text = names.Count == 1 ? "1 name" : $"{names.Count:N0} names";
    }

    private TableLayoutPanel Body()
    {
        FlowLayoutPanel kinds = new() { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = Padding.Empty };
        kinds.Controls.AddRange(
        [
            Kind("File names", FileNameKind.Name),
            Kind("File names without extension", FileNameKind.NameWithoutExtension),
            Kind("File names with path", FileNameKind.FullPath),
            Kind("Folders", FileNameKind.Folder),
        ]);
        FlowLayoutPanel options = new() { AutoSize = true, Margin = new Padding(0, 6, 0, 3) };
        options.Controls.AddRange([_duplicates, _wordWrap]);

        Button copy = new() { Text = "Copy to clipboard", AutoSize = true, Height = 27 };
        copy.Click += (_, _) => ClipboardText.Copy(this, _names.Text);
        Button exit = new() { Text = "Exit", Width = 80, Height = 27, DialogResult = DialogResult.Cancel };
        AcceptButton = copy;
        CancelButton = exit;
        FlowLayoutPanel buttons = new() { AutoSize = true, Anchor = AnchorStyles.Right, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([copy, exit]);

        TableLayoutPanel body = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.Controls.Add(kinds, 0, 0);
        body.Controls.Add(options, 0, 1);
        body.Controls.Add(_names, 0, 2);
        body.Controls.Add(_count, 0, 3);
        body.Controls.Add(buttons, 1, 3);
        foreach (Control wide in new Control[] { kinds, options, _names })
        {
            body.SetColumnSpan(wide, 2);
        }
        return body;
    }

    private RadioButton Kind(string text, FileNameKind kind)
    {
        RadioButton button = new() { Text = text, AutoSize = true, Checked = kind == _kind };
        button.CheckedChanged += (_, _) =>
        {
            if (button.Checked)
            {
                _kind = kind;
                ShowNames();
            }
        };
        return button;
    }
}
