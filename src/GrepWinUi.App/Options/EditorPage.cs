using GrepWinUi.App.Results;
using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Options;

/// <summary>Settings page "Editor": the program that "Edit" starts, with a test.</summary>
internal sealed class EditorPage : OptionsPage
{
    private const int FieldWidth = 420;

    /// <summary>Entry of the list: value for <see cref="EditorOptions.Name"/> and the shown text.</summary>
    private sealed record Choice(string Name, string Text)
    {
        public override string ToString() => Text;
    }

    private readonly ComboBox _editor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = FieldWidth };
    private readonly TextBox _program = new() { Width = FieldWidth };
    private readonly Button _browse = new() { Text = "...", Width = 32, Height = 23 };
    private readonly TextBox _arguments = new() { Width = FieldWidth };

    // Values of "Other program" while another entry shows its own ones.
    private string _otherProgram = "";
    private string _otherArguments = "";
    private bool _showsOther;

    /// <summary>Creates the page controls.</summary>
    public EditorPage()
    {
        Button test = new() { Text = "Test", AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
        test.Click += (_, _) => Test();
        _browse.Click += (_, _) => Browse();
        _editor.SelectedIndexChanged += (_, _) => ShowEditor();
        FlowLayoutPanel program = new() { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        program.Controls.AddRange([_program, _browse]);
        Label help = new()
        {
            AutoSize = true,
            MaximumSize = new Size(FieldWidth, 0),
            Margin = new Padding(3, 12, 3, 3),
            UseMnemonic = false,
            Text = "Used by Edit in the file view and in the right-click menu of the file list. Parameters: {file} is the path of the "
                + "file (keep the quotes around it), {line} the line number of the hit. Test opens a small text file at line 3.",
        };
        Controls.Add(Column(Caption("Editor"), _editor, Caption("Program"), program, Caption("Parameters"), _arguments, test, help));
    }

    /// <inheritdoc/>
    public override string Title => "Editor";

    /// <inheritdoc/>
    public override void LoadFrom(AppConfig config)
    {
        EditorOptions options = config.Editor;
        (_otherProgram, _otherArguments) = (options.Program, options.Arguments);
        string automatic = ExternalEditor.For(new EditorOptions(), File.Exists).Name;
        List<Choice> choices = [new(EditorOptions.Automatic, $"Automatic ({automatic})")];
        foreach (string name in ExternalEditor.Standard.Select(editor => editor.Name).Distinct())
        {
            bool exists = File.Exists(ExternalEditor.For(new EditorOptions { Name = name }, File.Exists).ProgramPath);
            if (exists || name == options.Name)
            {
                choices.Add(new Choice(name, exists ? name : name + " (not found)"));
            }
        }
        choices.Add(new Choice(EditorOptions.Other, "Other program"));
        _editor.Items.Clear();
        _editor.Items.AddRange([.. choices]);
        _editor.SelectedIndex = Math.Max(0, choices.FindIndex(choice => choice.Name == options.Name));
    }

    /// <inheritdoc/>
    public override void SaveTo(AppConfig config) => config.Editor = Edited();

    /// <inheritdoc/>
    public override string? Check() => ExternalEditor.ProblemOf(Edited(), File.Exists);

    private EditorOptions Edited()
    {
        KeepOther();
        return new EditorOptions { Name = ((Choice)_editor.SelectedItem!).Name, Program = _otherProgram, Arguments = _otherArguments };
    }

    private void KeepOther()
    {
        if (_showsOther)
        {
            (_otherProgram, _otherArguments) = (_program.Text.Trim(), _arguments.Text.Trim());
        }
    }

    /// <summary>Shows program and parameters of the chosen entry; they can be edited for "Other program" only.</summary>
    private void ShowEditor()
    {
        KeepOther();
        string name = ((Choice)_editor.SelectedItem!).Name;
        _showsOther = name == EditorOptions.Other;
        if (!_showsOther)
        {
            ExternalEditor editor = ExternalEditor.For(new EditorOptions { Name = name }, File.Exists);
            (_program.Text, _arguments.Text) = (editor.ProgramPath, editor.Arguments);
        }
        else if (_otherProgram.Length > 0)
        {
            (_program.Text, _arguments.Text) = (_otherProgram, _otherArguments);
        }
        // Else the values of the entry before stay, as an example to change.
        _program.ReadOnly = _arguments.ReadOnly = !_showsOther;
        _browse.Enabled = _showsOther;
    }

    private void Browse()
    {
        using OpenFileDialog dialog = new() { Title = "Editor", Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _program.Text = dialog.FileName;
        }
    }

    /// <summary>Opens a sample file with the values on the page (not saved yet).</summary>
    private void Test()
    {
        if (Check() is string problem)
        {
            MessageBox.Show(this, problem, "Editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        // A blank in the name: shows missing quotes around {file}.
        string path = Path.Combine(Path.GetTempPath(), "grepWinUi editor test.txt");
        try
        {
            File.WriteAllLines(path, ["Test of the editor from grepWinUi", "", "Line 3: the cursor should be in this line.", "", "You can close this file."]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        EditorStarter.Open(this, ExternalEditor.For(Edited(), File.Exists), path, 3);
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 8, 3, 0) };
}
