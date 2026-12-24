namespace GrepWinUi.App.Options;

/// <summary>Small window with a read-only text (fixed font, scrollable, can be copied) and a Close button.</summary>
internal sealed class TextInfoForm : Form
{
    /// <summary>Creates the window with <paramref name="title"/> and <paramref name="text"/>.</summary>
    public TextInfoForm(string title, string text)
    {
        Text = title;
        Icon = AppIcon.Shared;
        Size = new Size(720, 560);
        MinimumSize = new Size(400, 300);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        TextBox info = new()
        {
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Font = new Font(FontFamily.GenericMonospace, 9.75f),
            Text = text.ReplaceLineEndings("\r\n"),
            BackColor = SystemColors.Window,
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

        Controls.Add(info);
        Controls.Add(buttons);
        Shown += (_, _) =>
        {
            info.SelectionStart = 0;
            info.SelectionLength = 0;
        };
    }
}
