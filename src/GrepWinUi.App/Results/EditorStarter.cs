using System.ComponentModel;
using System.Diagnostics;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Results;

/// <summary>Opens files in the external editor (Settings, page "Editor").</summary>
internal static class EditorStarter
{
    /// <summary>Opens <paramref name="path"/> at <paramref name="line"/> with <paramref name="editor"/>; problems are shown in a message box.</summary>
    public static void Open(IWin32Window owner, ExternalEditor editor, string path, int line)
    {
        if (!File.Exists(path))
        {
            ShowProblem(owner, $"File not found:\n{path}");
            return;
        }
        if (!File.Exists(editor.ProgramPath))
        {
            ShowProblem(owner, $"The editor {editor.Name} was not found:\n{editor.ProgramPath}\n\nChoose another one in Options → Settings, page \"Editor\".");
            return;
        }
        try
        {
            using Process? process = Process.Start(
                new ProcessStartInfo(editor.ProgramPath, editor.ArgumentsFor(path, line)) { UseShellExecute = false });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            ShowProblem(owner, $"{editor.Name} can't be started:\n{ex.Message}");
        }
    }

    private static void ShowProblem(IWin32Window owner, string text) =>
        MessageBox.Show(owner, text, "Edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
