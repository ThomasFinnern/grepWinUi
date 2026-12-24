using System.ComponentModel;

namespace GrepWinUi.App.Help;

/// <summary>Modal dialog whose F1 opens the help at its section; the dialog stays open.</summary>
/// <param name="helpSection">Id of the README heading (<see cref="Core.Help.HelpSections"/>).</param>
internal abstract class DialogWithHelp(string helpSection) : Form
{
    /// <summary>
    /// Opens the help from a dialog at a section. Set by the window that opens the dialog; a dialog passes it on to
    /// the dialogs it opens itself.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Form, string>? ShowHelp { get; init; }

    /// <summary>F1: help. Handled here, so it works the same in every input.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F1 && ShowHelp is not null)
        {
            ShowHelp(this, helpSection);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
