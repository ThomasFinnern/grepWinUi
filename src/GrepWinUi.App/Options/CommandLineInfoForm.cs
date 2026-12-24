using CommandLine;

namespace GrepWinUi.App.Options;

/// <summary>
/// Options → Command line search parameters: all command line options with their parameter and all commands of an
/// items class, in a list (group Options / Commands; columns Name, Parameter, Description), with the syntax note.
/// </summary>
internal sealed class CommandLineInfoForm : Form
{
    /// <summary>Creates the window for the items class <typeparamref name="T"/>.</summary>
    public static CommandLineInfoForm For<T>(string title) => new(title, CommandLineHelp.Rows<T>());

    private CommandLineInfoForm(string title, IReadOnlyList<HelpRow> rows)
    {
        Text = title;
        Icon = AppIcon.Shared;
        Size = new Size(900, 600);
        MinimumSize = new Size(500, 300);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        ListView list = new()
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
        };
        list.Columns.Add("Name", 220);
        list.Columns.Add("Parameter", 230);
        list.Columns.Add("Description", 420);
        ListViewGroup options = new("Options");
        ListViewGroup commands = new("Commands");
        list.Groups.AddRange([options, commands]);
        foreach (HelpRow row in rows)
        {
            list.Items.Add(new ListViewItem([row.Name, row.Parameter, row.Description],
                row.Kind == HelpRowKind.Option ? options : commands));
        }

        Label note = new()
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 48,
            Padding = new Padding(4),
            Text = CommandLineHelp.SyntaxNote,
        };
        Button close = new() { Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        AcceptButton = close;
        CancelButton = close;
        FlowLayoutPanel buttons = new()
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(close);

        Controls.Add(list);
        Controls.Add(note);
        Controls.Add(buttons);
    }
}
