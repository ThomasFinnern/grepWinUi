namespace GrepWinUi.Core.AppData.Config;

/// <summary>Settings page "Editor": which program "Edit" starts (<see cref="Search.ExternalEditor.For"/>).</summary>
public sealed record EditorOptions
{
    /// <summary>Value of <see cref="Name"/>: the first known editor found on this PC.</summary>
    public const string Automatic = "Automatic";

    /// <summary>Value of <see cref="Name"/>: <see cref="Program"/> with <see cref="Arguments"/>.</summary>
    public const string Other = "Other";

    /// <summary><see cref="Automatic"/>, <see cref="Other"/> or the name of a known editor, e.g. "VS Code".</summary>
    public string Name { get; set; } = Automatic;

    /// <summary>Path of the other program; may hold environment variables.</summary>
    public string Program { get; set; } = "";

    /// <summary>Parameters of the other program, with <c>{file}</c> and <c>{line}</c>.</summary>
    public string Arguments { get; set; } = "\"{file}\"";
}
