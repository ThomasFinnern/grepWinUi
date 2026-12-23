using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Results;

/// <summary>View → Next / Previous match and file: the current place in the two panes (<see cref="ResultPosition"/>).</summary>
internal sealed partial class ResultForm
{
    private ResultPosition _position = new();
    private MatchStops? _stops;

    /// <summary>File on the matching lines page while it shows only one, else null.</summary>
    private int? _pageFile;

    /// <summary>View → Matches in selected file (true) or All matches (false).</summary>
    public bool OnlySelectedFile { get; private set; }

    /// <summary>
    /// Shows only the lines of the selected file (the first one when none is selected) or those of all files. The setting
    /// belongs to this window and stays for its next searches.
    /// </summary>
    public void ShowOnlySelectedFile(bool only)
    {
        if (only == OnlySelectedFile)
        {
            return;
        }
        OnlySelectedFile = only;
        ResultChanged?.Invoke(this, EventArgs.Empty);
        if (Result is null)
        {
            return;
        }
        _position = WithSelectedFile(Result, _position);
        MarkFile();
        _ = ShowMatchingLinesAgainAsync();
    }

    /// <summary>With "Matches in selected file" a file is always selected.</summary>
    private ResultPosition WithSelectedFile(SearchResult? result, ResultPosition position) =>
        OnlySelectedFile && position.File < 0 && result is { Files.Count: > 0 } ? new ResultPosition(0) : position;

    /// <summary>View → File view (F4): the selected file, without one the first.</summary>
    public void OpenSelectedFile() => OpenFileView(Math.Max(0, _position.File));

    /// <summary>Marks the row of the current file in the file list.</summary>
    private void MarkFile()
    {
        if (_position.File >= 0 && _fileListPane.CoreWebView2 is not null)
        {
            _ = _fileListPane.ExecuteScriptAsync(ResultPageScript.ShowFile(_position.File));
        }
    }

    /// <summary>True when there are matches to go to (a result with lines, option File contents on).</summary>
    public bool HasMatches => Result is SearchResult result && MatchStops.Exist(result, ViewOptions);

    /// <summary>Goes to the next (1) or previous (-1) match, also in another file.</summary>
    public void MoveMatch(int step)
    {
        if (HasMatches)
        {
            MoveTo(_position.MoveMatch(Stops(), step), markFile: true);
        }
    }

    /// <summary>Goes to the next (1) or previous (-1) file of the result.</summary>
    public void MoveFile(int step)
    {
        if (Result is { Files.Count: > 0 } result)
        {
            MoveTo(_position.MoveFile(result.Files.Count, step), markFile: true);
        }
    }

    /// <summary>Stops of the shown page, counted on first use.</summary>
    private MatchStops Stops() => _stops ??= MatchStops.Of(Result!, ViewOptions, _allLines || OnlySelectedFile);

    /// <summary>Shows a place in both panes and in the status bar.</summary>
    /// <param name="position">New place.</param>
    /// <param name="markFile">False when the file list marked the row itself (click).</param>
    private void MoveTo(ResultPosition position, bool markFile)
    {
        if (Result is null || _matchingLinesPane.CoreWebView2 is null)
        {
            return;
        }
        _position = position;
        if (markFile)
        {
            MarkFile();
        }
        if (OnlySelectedFile && position.File != _pageFile)
        {
            // Shows the place when the page of the other file is loaded.
            _ = ShowMatchingLinesAgainAsync();
        }
        else
        {
            ShowPosition();
        }
        if (!IsReplacing)
        {
            SetStatus(Status.At(position.Text(Stops())));
        }
    }

    /// <summary>Marks the current match in the matching lines (or scrolls to the current file), also after the page was built again.</summary>
    private void ShowPosition()
    {
        if (Result is null || _position.File < 0 || IsDisposed || (_pageFile is int shown && shown != _position.File))
        {
            return;
        }
        _position = _position.On(Stops()) with { Note = _position.Note };
        _ = _matchingLinesPane.ExecuteScriptAsync(ResultPageScript.ShowMatch(Stops().IndexOnPage(_position.Match, _pageFile), Stops().AreLines)
            + (_position.Match < 0 ? ResultPageScript.ScrollToFile(_position.File) : ""));
    }
}
