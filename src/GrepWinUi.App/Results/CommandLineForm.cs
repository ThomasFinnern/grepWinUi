using GrepWinUi.App.Help;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Help;

namespace GrepWinUi.App.Results;

/// <summary>
/// Tools → Copy search as command line: the search as a line for a batch file or a command file, which can be edited before it
/// is copied. Stays open after copying.
/// </summary>
internal sealed class CommandLineForm : DialogWithHelp
{
    private readonly SearchQuery _query;
    private readonly IReadOnlyList<string> _words;
    private readonly RadioButton _batchFile = new() { Text = "For a batch file (*.bat)", AutoSize = true, Checked = true };
    private readonly RadioButton _commandFile = new() { Text = "For a command file (CmdFile=file)", AutoSize = true };
    private readonly TextBox _line = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font(FontFamily.GenericMonospace, 9) };
    private readonly Label _notes = new() { AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 6, 3, 6) };

    /// <summary>Creates the window.</summary>
    /// <param name="query">Search of the active window.</param>
    /// <param name="words">Its command line (<see cref="CommandLineText.Words"/>).</param>
    public CommandLineForm(SearchQuery query, IReadOnlyList<string> words)
        : base(HelpSections.CommandLine)
    {
        (_query, _words) = (query, words);
        Text = "Copy search as command line";
        Icon = AppIcon.Shared;
        Size = new Size(680, 330);
        MinimumSize = new Size(480, 280);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _batchFile.CheckedChanged += (_, _) => ShowLine();
        Controls.Add(Body());
        ShowLine();
    }

    private void ShowLine()
    {
        _line.Text = _batchFile.Checked
            ? CommandLineText.ForBatchFile(_words, Environment.ProcessPath ?? Application.ExecutablePath)
            : CommandLineText.ForCommandFile(_words);
        _line.Select(_line.TextLength, 0);
        _notes.Text = CommandLineText.Notes(_query, _line.Text, _batchFile.Checked);
    }

    private TableLayoutPanel Body()
    {
        Button copy = new() { Text = "Copy to clipboard", AutoSize = true, Height = 27 };
        copy.Click += (_, _) => ClipboardText.Copy(this, _line.Text);
        Button exit = new() { Text = "Exit", Width = 80, Height = 27, DialogResult = DialogResult.Cancel };
        AcceptButton = copy;
        CancelButton = exit;
        FlowLayoutPanel buttons = new() { AutoSize = true, Anchor = AnchorStyles.Right, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([copy, exit]);

        TableLayoutPanel body = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (Control control in new Control[] { _batchFile, _commandFile, _line, _notes, buttons })
        {
            body.RowStyles.Add(control == _line ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            body.Controls.Add(control);
        }
        return body;
    }
}
