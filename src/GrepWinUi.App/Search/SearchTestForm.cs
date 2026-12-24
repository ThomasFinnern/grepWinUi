using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;
using static GrepWinUi.App.Search.SearchFormControls;

namespace GrepWinUi.App.Search;

/// <summary>
/// Tools → Test search string: shows the hits in a sample text while typing, and a table of them with their groups.
/// Stays open beside the main window. The test runs in the background, so a slow expression doesn't block.
/// </summary>
internal sealed class SearchTestForm : Form
{
    private readonly TextBox _searchString = new() { Dock = DockStyle.Fill, Font = new Font("Consolas", 10f) };
    private readonly CheckBox _regex = Check("Regular expression");
    private readonly CheckBox _matchCase = Check("Match case");
    private readonly CheckBox _wholeWords = Check("Whole words only");
    private readonly CheckBox _wholeLine = Check("Match whole line");
    private readonly Label _problem = new() { AutoSize = true, ForeColor = Color.Firebrick, UseMnemonic = false, Margin = new Padding(3, 3, 3, 3) };
    private readonly SampleTextBox _sample = new() { Dock = DockStyle.Fill };
    private readonly Label _summary = new() { AutoSize = true, Margin = new Padding(3, 4, 3, 6) };
    private readonly ListView _hits = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
    private readonly System.Windows.Forms.Timer _typing = new() { Interval = 200 };
    private readonly Action _showRegexInfo;
    private CancellationTokenSource? _running;

    /// <summary>Creates the window.</summary>
    /// <param name="query">Search string and options to start with.</param>
    /// <param name="sampleText">Sample text of the last time.</param>
    /// <param name="showRegexInfo">Opens the reference of regular expressions.</param>
    /// <param name="useForSearch">Takes the tested search string and options.</param>
    public SearchTestForm(SearchQuery query, string sampleText, Action showRegexInfo, Action<SearchQuery> useForSearch)
    {
        _showRegexInfo = showRegexInfo;
        Text = "Test search string";
        Icon = AppIcon.Shared;
        Size = new Size(760, 620);
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _searchString.Text = query.SearchString;
        _regex.Checked = query.RegularExpression;
        _matchCase.Checked = query.MatchCase;
        _wholeWords.Checked = query.WholeWordsOnly;
        _wholeLine.Checked = query.MatchWholeLine;
        _sample.Text = sampleText;

        Button regexInfo = new() { Text = "RegEx Info", AutoSize = true, Height = 27 };
        regexInfo.Click += (_, _) => showRegexInfo();
        Button clear = new() { Text = "Clear sample text", AutoSize = true, Height = 27 };
        clear.Click += (_, _) => _sample.ClearText();
        Button use = new() { Text = "Use for search", AutoSize = true, Height = 27 };
        use.Click += (_, _) => useForSearch(TestedQuery());
        Button exit = new() { Text = "Exit", Width = 80, Height = 27 };
        exit.Click += (_, _) => Close();
        CancelButton = exit;
        Controls.Add(Body(regexInfo, clear, use, exit));

        _typing.Tick += (_, _) =>
        {
            _typing.Stop();
            _ = TestAsync();
        };
        _searchString.TextChanged += (_, _) => TestSoon();
        _sample.TextChanged += (_, _) => TestSoon();
        foreach (CheckBox option in new[] { _regex, _matchCase, _wholeWords, _wholeLine })
        {
            option.CheckedChanged += (_, _) => TestSoon();
        }
        Shown += (_, _) => _ = TestAsync();
    }

    /// <summary>The sample text, to keep it for the next time.</summary>
    public string SampleText => _sample.Text;

    private TableLayoutPanel Body(Button regexInfo, Button clear, Button use, Button exit)
    {
        TableLayoutPanel search = new() { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
        search.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        search.Controls.Add(Caption("Search string"), 0, 0);
        search.Controls.Add(_searchString, 1, 0);

        TableLayoutPanel buttons = new() { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 6, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttons.Controls.Add(Row(regexInfo, clear), 0, 0);
        buttons.Controls.Add(Row(use, exit), 1, 0);

        TableLayoutPanel body = new() { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Control[] rows = [search, Row(_regex, _matchCase, _wholeWords, _wholeLine), _problem, Caption("Sample text (type or paste)"), _sample, _summary, _hits, buttons];
        foreach (Control row in rows)
        {
            body.RowStyles.Add(row == _sample ? new RowStyle(SizeType.Percent, 55)
                : row == _hits ? new RowStyle(SizeType.Percent, 45)
                : new RowStyle(SizeType.AutoSize));
            body.Controls.Add(row);
        }
        return body;
    }

    private SearchQuery TestedQuery() => new()
    {
        SearchString = _searchString.Text,
        RegularExpression = _regex.Checked,
        MatchCase = _matchCase.Checked,
        WholeWordsOnly = _wholeWords.Checked,
        MatchWholeLine = _wholeLine.Checked,
    };

    /// <summary>Tests again when no key was pressed for a moment.</summary>
    private void TestSoon()
    {
        _running?.Cancel();
        _typing.Stop();
        _typing.Start();
    }

    /// <summary>Tests in the background and shows the result, unless something was changed meanwhile.</summary>
    private async Task TestAsync()
    {
        _running?.Cancel();
        using CancellationTokenSource running = new();
        _running = running;
        SearchQuery query = TestedQuery();
        string text = _sample.Text;
        try
        {
            SearchTestResult result = await Task.Run(() => SearchTest.Run(query, text, running.Token));
            if (!running.IsCancellationRequested && !IsDisposed)
            {
                Show(result);
            }
        }
        catch (OperationCanceledException)
        {
            // Changed or closed: the next test shows its result.
        }
        finally
        {
            if (_running == running)
            {
                _running = null;
            }
        }
    }

    private void Show(SearchTestResult result)
    {
        _problem.Text = result.Problem ?? "";
        _summary.Text = result.Summary();
        _sample.Mark(result.Hits.Select(hit => (hit.Start, hit.Text.Length)));

        _hits.BeginUpdate();
        _hits.Items.Clear();
        string[] titles = ["Line", "Hit", .. result.GroupNames];
        // The same columns stay, with the widths the user gave them.
        if (!titles.SequenceEqual(_hits.Columns.Cast<ColumnHeader>().Select(column => column.Text)))
        {
            _hits.Columns.Clear();
            _hits.Columns.AddRange([.. titles.Select((title, index) => new ColumnHeader { Text = title, Width = index == 0 ? 50 : index == 1 ? 240 : 130 })]);
        }
        _hits.Items.AddRange([.. result.Hits.Select(hit => new ListViewItem(
            [hit.Line.ToString(), hit.Text.Length == 0 ? "(empty)" : hit.Text, .. hit.Groups.Select(group => group ?? "(not used)")]))]);
        _hits.EndUpdate();
    }

    /// <summary>Ctrl+W closes the window, as everywhere. F1 opens RegEx Info.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.W))
        {
            BeginInvoke(Close);
            return true;
        }
        if (keyData == Keys.F1)
        {
            _showRegexInfo();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Stops a running test.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _running?.Cancel();
        _typing.Dispose();
        base.OnFormClosed(e);
    }
}
