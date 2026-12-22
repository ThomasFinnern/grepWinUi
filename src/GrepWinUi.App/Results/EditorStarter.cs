using System.ComponentModel;
using System.Diagnostics;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Results;

/// <summary>Opens files in the external editor (first existing one of <see cref="ExternalEditor.Standard"/>).</summary>
internal static class EditorStarter
{
    /// <summary>The editor used on this PC.</summary>
    public static ExternalEditor Editor { get; } = ExternalEditor.FirstExisting(ExternalEditor.Standard, File.Exists);

    /// <summary>Opens <paramref name="path"/> at <paramref name="line"/>; problems are shown in a message box.</summary>
    public static void Open(IWin32Window owner, string path, int line)
    {
        if (!File.Exists(path))
        {
            ShowProblem(owner, $"File not found:\n{path}");
            return;
        }
        try
        {
            using Process? process = Process.Start(
                new ProcessStartInfo(Editor.ProgramPath, Editor.ArgumentsFor(path, line)) { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            ShowProblem(owner, $"{Editor.Name} can't be started:\n{ex.Message}");
        }
    }

    private static void ShowProblem(IWin32Window owner, string text) =>
        MessageBox.Show(owner, text, "Edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
