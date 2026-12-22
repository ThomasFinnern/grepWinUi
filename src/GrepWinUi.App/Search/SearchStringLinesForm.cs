using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Search;

/// <summary>
/// "Search for several strings" ("..." button of the search string): one search string per line on the left, the
/// saved search strings on the right (double click or "Add" puts one on a new line). OK combines the lines into
/// one search string (<see cref="SearchStringLines"/>).
/// </summary>
internal sealed class SearchStringLinesForm : Form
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
    private readonly CheckBox _areRegex = new() { Text = "Lines are regular expressions", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };

    /// <summary>Creates the window.</summary>
    /// <param name="searchString">Current search string; split into lines when it is a list already.</param>
    /// <param name="regularExpression">Current value of "Regular expression".</param>
    /// <param name="savedStrings">Entries of the search string dropdown.</param>
    public SearchStringLinesForm(string searchString, bool regularExpression, IEnumerable<string> savedStrings)
    {
        Text = "Search for several strings";
        Size = new Size(680, 420);
        MinimumSize = new Size(460, 280);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;

        SearchStringLines lines = SearchStringLines.Split(searchString, regularExpression);
        _lines.Lines = [.. lines.Lines];
        _areRegex.Checked = lines.AreRegex;
        _saved.Items.AddRange([.. savedStrings.Where(text => text.Length > 0)]);
        _saved.DoubleClick += (_, _) => AddSaved();

        Controls.Add(Body());
        Shown += (_, _) => _lines.Select(_lines.TextLength, 0);
    }

    /// <summary>Combined search string after OK.</summary>
    public string SearchString { get; private set; } = "";

    /// <summary>Value for "Regular expression" after OK.</summary>
    public bool RegularExpression { get; private set; }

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
        body.Controls.Add(new Label { Text = "One search string per line (a line with any of them is found)", AutoSize = true }, 0, 0);
        body.Controls.Add(new Label { Text = "Saved search strings", AutoSize = true }, 2, 0);
        body.Controls.Add(_lines, 0, 1);
        body.Controls.Add(add, 1, 1);
        body.Controls.Add(_saved, 2, 1);
        body.Controls.Add(_areRegex, 0, 2);
        body.Controls.Add(buttons, 2, 2);
        return body;
    }

    /// <summary>Puts the selected saved string on a new line (nothing when the line is there already).</summary>
    private void AddSaved()
    {
        if (_saved.SelectedItem is string text && !_lines.Lines.Contains(text, StringComparer.Ordinal))
        {
            _lines.Lines = [.. _lines.Lines.Where(line => line.Length > 0), text];
            _lines.Select(_lines.TextLength, 0);
            _lines.ScrollToCaret();
        }
    }

    private void Accept()
    {
        SearchStringLines lines = new(_lines.Lines, _areRegex.Checked);
        if (lines.Problem() is string problem)
        {
            MessageBox.Show(this, "Not a valid regular expression:\n" + problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        (SearchString, RegularExpression) = lines.Combine();
        DialogResult = DialogResult.OK;
    }
}
