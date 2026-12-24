using GrepWinUi.App.Help;
using GrepWinUi.Core.Help;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Search;

/// <summary>
/// Window of the "..." buttons in the search dialog: one entry per line on the left, the saved entries of the
/// dropdown on the right (double click or "Add" puts one on a new line). OK combines the lines into one input text
/// (<see cref="ILineList"/>: search strings, file names, skipped folders, skipped extensions).
/// </summary>
internal sealed class LinesForm : DialogWithHelp
{
    private readonly TextBox _lines = new()
    {
        Multiline = true,
        AcceptsReturn = true,
        WordWrap = false,
        ScrollBars = ScrollBars.Both,
        Dock = DockStyle.Fill,
    };
    private readonly ListBox _saved = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly LinesFormContent _content;
    private readonly CheckBox _areRegex = new() { Text = "Lines are regular expressions", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };

    /// <summary>Creates the window.</summary>
    /// <param name="content">Texts and functions of the input.</param>
    /// <param name="current">Current input as lines.</param>
    /// <param name="savedEntries">Entries of the input's dropdown.</param>
    public LinesForm(LinesFormContent content, ILineList current, IEnumerable<string> savedEntries)
        : base(content.HelpSection)
    {
        _content = content;
        Text = content.Title;
        Icon = AppIcon.Shared;
        Size = new Size(680, 420);
        MinimumSize = new Size(460, 280);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;

        _lines.Lines = [.. current.Lines];
        _areRegex.Checked = current.AreRegex;
        _areRegex.Visible = content.HasRegex;
        _saved.Items.AddRange([.. savedEntries.Where(text => text.Length > 0)]);
        _saved.DoubleClick += (_, _) => AddSaved();

        Controls.Add(Body());
        Shown += (_, _) => _lines.Select(_lines.TextLength, 0);
    }

    /// <summary>Combined input text after OK.</summary>
    public string ResultText { get; private set; } = "";

    /// <summary>True when <see cref="ResultText"/> is a regular expression.</summary>
    public bool ResultIsRegex { get; private set; }

    private Control Body()
    {
        Button add = new() { Text = "< Add", AutoSize = true, Anchor = AnchorStyles.None };
        add.Click += (_, _) => AddSaved();
        Button ok = new() { Text = "OK", Width = 80, Height = 27 };
        ok.Click += (_, _) => Accept();
        Button cancel = new() { Text = "Cancel", Width = 80, Height = 27, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;
        FlowLayoutPanel buttons = new() { AutoSize = true, Anchor = AnchorStyles.Right, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([ok, cancel]);

        TableLayoutPanel body = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Padding = new Padding(8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.Controls.Add(new Label { Text = _content.LinesLabel, AutoSize = true }, 0, 0);
        body.Controls.Add(new Label { Text = _content.SavedLabel, AutoSize = true }, 2, 0);
        body.Controls.Add(_lines, 0, 1);
        body.Controls.Add(add, 1, 1);
        body.Controls.Add(_saved, 2, 1);
        body.Controls.Add(_areRegex, 0, 2);
        body.Controls.Add(buttons, 2, 2);
        return body;
    }

    /// <summary>Puts the selected saved entry on new lines (lines that are there already are left out).</summary>
    private void AddSaved()
    {
        if (_saved.SelectedItem is string entry)
        {
            _lines.Lines = [.. _lines.Lines.Where(line => line.Length > 0)
                .Concat(_content.LinesOfEntry(entry, _areRegex.Checked)).Distinct(_content.Comparer)];
            _lines.Select(_lines.TextLength, 0);
            _lines.ScrollToCaret();
        }
    }

    private void Accept()
    {
        ILineList lines = _content.Create(_lines.Lines, _areRegex.Checked);
        if (lines.Problem() is string problem)
        {
            MessageBox.Show(this, "Not a valid regular expression:\n" + problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        (ResultText, ResultIsRegex) = lines.Combine();
        DialogResult = DialogResult.OK;
    }
}

/// <summary>What <see cref="LinesForm"/> needs to know about its input.</summary>
/// <param name="Title">Window title.</param>
/// <param name="LinesLabel">Label above the lines.</param>
/// <param name="SavedLabel">Label above the saved entries.</param>
/// <param name="Create">Makes the line list from the edited lines and "Lines are regular expressions".</param>
/// <param name="LinesOfEntry">Lines of one saved entry (true: lines are regular expressions).</param>
/// <param name="Comparer">Decides if two lines are the same.</param>
/// <param name="HasRegex">False hides "Lines are regular expressions".</param>
/// <param name="HelpSection">Section of the help that F1 opens.</param>
internal sealed record LinesFormContent(
    string Title,
    string LinesLabel,
    string SavedLabel,
    Func<IReadOnlyList<string>, bool, ILineList> Create,
    Func<string, bool, IReadOnlyList<string>> LinesOfEntry,
    StringComparer Comparer,
    bool HasRegex = true,
    string HelpSection = HelpSections.FilesAndFolders)
{
    /// <summary>Search string: several strings, a line with any of them is found.</summary>
    public static LinesFormContent SearchStrings { get; } = new(
        "Search for several strings", "One search string per line (any of them is found)", "Saved search strings",
        (lines, areRegex) => new SearchStringLines(lines, areRegex), (entry, _) => [entry], StringComparer.Ordinal,
        HelpSection: HelpSections.SearchString);

    /// <summary>File names: one pattern per line; a saved entry like "*.cs *.md" gives two lines.</summary>
    public static LinesFormContent FileNames { get; } = new(
        "File names", "One file name per line, e.g. *.cs", "Saved file names",
        (lines, areRegex) => new FileNameLines(lines, areRegex),
        (entry, areRegex) => FileNameLines.Split(entry, areRegex).Lines, StringComparer.OrdinalIgnoreCase);

    /// <summary>Skip folders: one folder name per line, common names to add.</summary>
    public static LinesFormContent SkippedFolders { get; } = new(
        "Skip folders", "One folder name per line, e.g. bin or obj*", "Common names",
        (lines, areRegex) => new SkippedFolderLines(lines, areRegex),
        (entry, areRegex) => [SkippedFolderLines.LineOf(entry, areRegex)], StringComparer.OrdinalIgnoreCase);

    /// <summary>Skip by extension: one extension per line, common ones to add.</summary>
    public static LinesFormContent SkippedExtensions { get; } = new(
        "Skip by extension", "One extension per line, e.g. *.exe", "Common extensions",
        (lines, _) => new SkippedExtensionLines(lines), (entry, _) => [entry], StringComparer.OrdinalIgnoreCase, HasRegex: false);
}
