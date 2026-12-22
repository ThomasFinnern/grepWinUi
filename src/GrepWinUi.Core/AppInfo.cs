namespace GrepWinUi.Core;

/// <summary>Static facts about the application (name, version).</summary>
public static class AppInfo
{
    /// <summary>Product name shown in window titles.</summary>
    public const string ProductName = "grepWinUi";

    /// <summary>Builds the main window title, e.g. "grepWinUi 0.2.0" or "grepWinUi 0.2.0.1".</summary>
    /// <param name="version">Application version; the fourth digit (steps) is shown only when it is not 0.</param>
    public static string MainWindowTitle(Version version) =>
        $"{ProductName} {version.ToString(version.Revision > 0 ? 4 : 3)}";
}
