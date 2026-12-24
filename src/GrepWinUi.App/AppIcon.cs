namespace GrepWinUi.App;

/// <summary>Icon of the program, for the title bars of its windows.</summary>
internal static class AppIcon
{
    /// <summary>The icon of the program file; one object shared by all windows (never dispose it).</summary>
    public static Icon? Shared { get; } = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
}
