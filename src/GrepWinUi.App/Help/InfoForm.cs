using GrepWinUi.Core;
using GrepWinUi.Core.Help;

namespace GrepWinUi.App.Help;

/// <summary>Help → Info...: versions, license, link to the project; the text can be copied for error reports.</summary>
internal sealed class InfoForm : Form
{
    /// <summary>Creates the window.</summary>
    /// <param name="info">Text of <see cref="InfoText"/>.</param>
    public InfoForm(string info)
    {
        Text = $"{AppInfo.ProductName} info";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        Label text = new() { Text = info, UseMnemonic = false, AutoSize = true, Margin = new Padding(3, 3, 3, 10) };
        LinkLabel link = new() { Text = InfoText.ProjectUrl, AutoSize = true, Margin = new Padding(3, 3, 3, 14) };
        link.LinkClicked += (_, _) => WebLink.Open(this, InfoText.ProjectUrl);
        Button copy = new() { Text = "Copy text", Width = 90, Height = 27 };
        copy.Click += (_, _) => ClipboardText.Copy(this, info.ReplaceLineEndings());
        Button close = new() { Text = "Close", Width = 90, Height = 27, DialogResult = DialogResult.Cancel };
        AcceptButton = close;
        CancelButton = close;
        FlowLayoutPanel buttons = new() { AutoSize = true, Anchor = AnchorStyles.Right, Margin = Padding.Empty, WrapContents = false };
        buttons.Controls.AddRange([copy, close]);

        TableLayoutPanel body = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(14) };
        body.Controls.Add(text);
        body.Controls.Add(link);
        body.Controls.Add(buttons);
        Controls.Add(body);
        ActiveControl = close;
    }
}
