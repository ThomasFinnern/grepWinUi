using GrepWinUi.App.Results;
using GrepWinUi.Core.AppData.CommandLine;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Search → Select all and Tools → Copy file/folder names to clipboard.</summary>
public sealed partial class MainForm
{
    private void SelectAll() => (ActiveMdiChild as ResultForm)?.SelectAll();

    /// <summary>Tools → Copy search description to clipboard: the active window's search as one line of text.</summary>
    private void CopySearchDescription()
    {
        if (ActiveMdiChild is ResultForm form)
        {
            ClipboardText.Copy(this, SearchQueryText.Description(form.Query));
        }
    }

    /// <summary>Tools → Copy search as command line: window with the line that starts the active window's search.</summary>
    private void CopyCommandLine()
    {
        if (ActiveMdiChild is ResultForm form)
        {
            using CommandLineForm window = new(form.Query, CommandLineText.Words(form.Query, form.ViewOptions, NewCommandLineTarget())) { ShowHelp = ShowHelpSection };
            window.ShowDialog(this);
        }
    }

    /// <summary>Opens the window with the names of the active window's found files.</summary>
    private void CopyNames()
    {
        if (ActiveMdiChild is ResultForm { Result: SearchResult { Files.Count: > 0 } result })
        {
            using CopyNamesForm names = new([.. result.Files.Select(file => file.Path)]);
            names.ShowDialog(this);
        }
    }
}
