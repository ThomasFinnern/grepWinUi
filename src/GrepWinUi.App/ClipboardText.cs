namespace GrepWinUi.App;

/// <summary>Copies text to the clipboard; shows a message when another program blocks it.</summary>
internal static class ClipboardText
{
    /// <summary>Copies <paramref name="text"/> (nothing when empty).</summary>
    public static void Copy(IWin32Window owner, string text)
    {
        if (text.Length == 0)
        {
            return;
        }
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.ExternalException ex)
        {
            MessageBox.Show(owner, "The clipboard is in use by another program.\n" + ex.Message, "Not copied",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
