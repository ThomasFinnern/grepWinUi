using System.Runtime.InteropServices;

namespace GrepWinUi.App.Search;

/// <summary>Input for plain text whose hits get a yellow background. Marking changes neither cursor, scroll position nor undo.</summary>
internal sealed class SampleTextBox : RichTextBox
{
    private const int GetOleInterface = 0x400 + 60;
    private const int SuspendUndo = -9999995;
    private const int ResumeUndo = -9999994;
    private const int AutoColor = -9999997;
    private static readonly int HitColor = ColorTranslator.ToWin32(Color.FromArgb(0xFF, 0xF5, 0x9D));

    /// <summary>Creates the input.</summary>
    public SampleTextBox()
    {
        DetectUrls = false;
        WordWrap = false;
        HideSelection = false;
        ScrollBars = RichTextBoxScrollBars.Both;
        Font = new Font("Consolas", 10f);
    }

    private bool _marking;

    /// <summary>Not raised by <see cref="Mark"/>: each mark would count as a change.</summary>
    protected override void OnTextChanged(EventArgs e)
    {
        if (!_marking)
        {
            base.OnTextChanged(e);
        }
    }

    /// <summary>Marks these parts of the text; all other marks go.</summary>
    public void Mark(IEnumerable<(int Start, int Length)> hits)
    {
        SendMessage(Handle, GetOleInterface, 0, out IntPtr pointer);
        if (pointer == IntPtr.Zero)
        {
            return;
        }
        // The text object model of the RichEdit control (ITextDocument): formats ranges without selecting them.
        dynamic document = Marshal.GetObjectForIUnknown(pointer);
        Marshal.Release(pointer);
        _marking = true;
        document.Undo(SuspendUndo);
        document.Freeze();
        try
        {
            document.Range(0, TextLength).Font.BackColor = AutoColor;
            foreach ((int start, int length) in hits)
            {
                document.Range(start, start + length).Font.BackColor = HitColor;
            }
        }
        finally
        {
            document.Unfreeze();
            document.Undo(ResumeUndo);
            _marking = false;
        }
    }

    /// <summary>Removes the text and puts the cursor there; Ctrl+Z brings it back.</summary>
    public void ClearText()
    {
        SelectAll();
        SelectedText = "";
        Focus();
    }

    /// <summary>Pastes as plain text, without colors and fonts of the source.</summary>
    protected override bool ProcessCmdKey(ref Message m, Keys keyData)
    {
        if (keyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert))
        {
            if (Clipboard.ContainsText())
            {
                SelectedText = Clipboard.GetText();
            }
            return true;
        }
        return base.ProcessCmdKey(ref m, keyData);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, out IntPtr lParam);
}
