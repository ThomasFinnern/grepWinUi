using GrepWinUi.Core.Search;

namespace GrepWinUi.App.Results;

/// <summary>View → Next / Previous match and file: the current place in the two panes (<see cref="ResultPosition"/>).</summary>
internal sealed partial class ResultForm
{
    private ResultPosition _position = new();
    private MatchStops? _stops;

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
    private MatchStops Stops() => _stops ??= MatchStops.Of(Result!, ViewOptions, _allLines);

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
        if (markFile && position.File >= 0)
        {
            _ = _fileListPane.ExecuteScriptAsync(ResultPageScript.ShowFile(position.File));
        }
        ShowPosition();
        if (!IsReplacing)
        {
            SetStatus(Status.At(position.Text(Stops())));
        }
    }

    /// <summary>Marks the current match in the matching lines (or scrolls to the current file), also after the page was built again.</summary>
    private void ShowPosition()
    {
        if (Result is null || _position.File < 0 || IsDisposed)
        {
            return;
        }
        _position = _position.On(Stops()) with { Note = _position.Note };
        _ = _matchingLinesPane.ExecuteScriptAsync(ResultPageScript.ShowMatch(_position.Match, Stops().AreLines)
            + (_position.Match < 0 ? ResultPageScript.ScrollToFile(_position.File) : ""));
    }
}
