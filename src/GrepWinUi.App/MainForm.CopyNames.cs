using GrepWinUi.App.Results;
using GrepWinUi.Core.Search;

namespace GrepWinUi.App;

/// <summary>Search → Select all and Tools → Copy file/folder names to clipboard.</summary>
public sealed partial class MainForm
{
    private void SelectAll() => (ActiveMdiChild as ResultForm)?.SelectAll();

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
