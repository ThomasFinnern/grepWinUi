namespace GrepWinUi.Core.Help;

/// <summary>Text of Help → Info..., also to copy into error reports: so no user name in the settings folder.</summary>
public static class InfoText
{
    /// <summary>Home page of the program.</summary>
    public const string ProjectUrl = "https://github.com/ThomasFinnern/grepWinUi";

    /// <summary>Page for problems and wishes.</summary>
    public const string ProblemUrl = ProjectUrl + "/issues";

    /// <summary>The text.</summary>
    /// <param name="version">Application version.</param>
    /// <param name="windows">Windows version.</param>
    /// <param name="dotNet">.NET version, e.g. ".NET 10.0.1".</param>
    /// <param name="webView">Version of the WebView2 Runtime, null when it is not installed.</param>
    public static string Create(Version version, string windows, string dotNet, string? webView) => $"""
        {AppInfo.MainWindowTitle(version)}
        Searches and replaces text in files.

        License: GNU Affero General Public License 3 (AGPL-3.0)
        Uses Markdig and Microsoft WebView2, see THIRD-PARTY-NOTICES.txt

        {windows}
        {dotNet}
        WebView2 {webView ?? "not installed"}

        Settings: %AppData%\{AppInfo.ProductName}
        """;
}
