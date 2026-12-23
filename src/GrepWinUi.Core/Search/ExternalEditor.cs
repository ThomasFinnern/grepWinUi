using System.Globalization;
using GrepWinUi.Core.AppData.Config;

namespace GrepWinUi.Core.Search;

/// <summary>An external editor that opens a file at a line.</summary>
/// <param name="Name">Name shown to the user, e.g. "Notepad++".</param>
/// <param name="Program">Full path of the program; may hold environment variables (%ProgramFiles%).</param>
/// <param name="Arguments">Arguments with the placeholders <c>{file}</c> and <c>{line}</c>.</param>
public sealed record ExternalEditor(string Name, string Program, string Arguments)
{
    /// <summary>Known editors, the preferred ones first; Windows Notepad (no line) is always there.</summary>
    public static IReadOnlyList<ExternalEditor> Standard { get; } =
    [
        new("Notepad++", @"%ProgramFiles%\Notepad++\notepad++.exe", "-n{line} \"{file}\""),
        new("Notepad++", @"%ProgramFiles(x86)%\Notepad++\notepad++.exe", "-n{line} \"{file}\""),
        new("VS Code", @"%LocalAppData%\Programs\Microsoft VS Code\Code.exe", "-g \"{file}:{line}\""),
        new("VS Code", @"%ProgramFiles%\Microsoft VS Code\Code.exe", "-g \"{file}:{line}\""),
        new("Notepad", @"%SystemRoot%\System32\notepad.exe", "\"{file}\""),
    ];

    /// <summary><see cref="Program"/> with the environment variables replaced.</summary>
    public string ProgramPath => Environment.ExpandEnvironmentVariables(Program);

    /// <summary>First editor whose program exists, else the last one.</summary>
    /// <param name="editors">Editors, the preferred ones first (at least one).</param>
    /// <param name="exists">Tells whether a program file exists (<see cref="File.Exists(string)"/>).</param>
    public static ExternalEditor FirstExisting(IReadOnlyList<ExternalEditor> editors, Func<string, bool> exists) =>
        editors.FirstOrDefault(editor => exists(editor.ProgramPath)) ?? editors[^1];

    /// <summary>
    /// The editor of the settings. A chosen one that is missing is still returned (its start is then reported), only
    /// "Automatic" (and an unknown name) takes the first existing one.
    /// </summary>
    public static ExternalEditor For(EditorOptions options, Func<string, bool> exists)
    {
        if (options.Name == EditorOptions.Other)
        {
            string program = options.Program.Trim().Trim('"');
            return new ExternalEditor(Path.GetFileNameWithoutExtension(program), program, options.Arguments);
        }
        ExternalEditor[] chosen = [.. Standard.Where(editor => editor.Name == options.Name)];
        return FirstExisting(chosen.Length > 0 ? chosen : Standard, exists);
    }

    /// <summary>What is wrong with the values of "Other program"; null when they can be used.</summary>
    public static string? ProblemOf(EditorOptions options, Func<string, bool> exists)
    {
        if (options.Name != EditorOptions.Other)
        {
            return null;
        }
        ExternalEditor editor = For(options, exists);
        return editor.Program.Length == 0 ? "Please choose the program of the editor."
            : !exists(editor.ProgramPath) ? $"The program of the editor was not found:\n{editor.ProgramPath}"
            : !editor.Arguments.Contains("{file}", StringComparison.Ordinal)
                ? "The parameters of the editor need {file}, else it opens without the file. Example: \"{file}\""
            : null;
    }

    /// <summary>Arguments to open <paramref name="file"/> at <paramref name="line"/> (from 1).</summary>
    public string ArgumentsFor(string file, int line) => Arguments
        // {file} last: a path may contain the text "{line}".
        .Replace("{line}", line.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
        .Replace("{file}", file, StringComparison.Ordinal);
}
