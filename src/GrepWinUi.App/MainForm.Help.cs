using System.Reflection;
using System.Runtime.InteropServices;
using GrepWinUi.App.Help;
using GrepWinUi.Core.Help;
using Microsoft.Web.WebView2.Core;

namespace GrepWinUi.App;

/// <summary>Help menu: Help (README), RegEx Info, Info...</summary>
public sealed partial class MainForm
{
    private HelpPageForm? _help;
    private HelpPageForm? _regexInfo;

    /// <summary>Help → Help (F1): the README that was built into this version.</summary>
    private void ShowHelp() => ShowHelpPage(ref _help, "grepWinUi help", () => HelpHtml.FromMarkdown("grepWinUi help", Readme(), EmbeddedFile));

    /// <summary>F1 in a modal dialog (<see cref="DialogWithHelp"/>) or the file view: the help at its section; the window stays open.</summary>
    private void ShowHelpSection(Form dialog, string section)
    {
        ShowHelp();
        _help?.ShowFromDialog(dialog, section);
    }

    /// <summary>Help → RegEx Info.</summary>
    private void ShowRegexInfo() => ShowHelpPage(ref _regexInfo, "RegEx Info", RegexReference.Page);

    /// <summary>Opens the window, or brings the open one to the front.</summary>
    private void ShowHelpPage(ref HelpPageForm? form, string title, Func<string> html)
    {
        if (form is null || form.IsDisposed)
        {
            form = new HelpPageForm(title, WebViewEnvironment(), html());
            form.Show(this);
        }
        form.Activate();
    }

    private static string Readme()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("README.md")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    /// <summary>A file built into the program, null if there is none with this name. Images of the README have their path as name.</summary>
    private static byte[]? EmbeddedFile(string name)
    {
        using Stream? stream = name.Length == 0 ? null : Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }
        using MemoryStream content = new();
        stream.CopyTo(content);
        return content.ToArray();
    }

    /// <summary>Help → Report a problem ...: opens the page in the browser; nothing is sent.</summary>
    private void ReportProblem() => WebLink.Open(this, InfoText.ProblemUrl);

    /// <summary>Help → Info...</summary>
    private void ShowInfo()
    {
        using InfoForm info = new(InfoText.Create(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0),
            RuntimeInformation.OSDescription, RuntimeInformation.FrameworkDescription, WebViewVersion()));
        info.ShowDialog(this);
    }

    private static string? WebViewVersion()
    {
        try
        {
            return CoreWebView2Environment.GetAvailableBrowserVersionString();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            return null;
        }
    }
}
