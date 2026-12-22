namespace GrepWinUi.Core.Search;

/// <summary>Entries of one search input as lines, for the window of its "..." button (one entry per line).</summary>
public interface ILineList
{
    /// <summary>The entries.</summary>
    IReadOnlyList<string> Lines { get; }

    /// <summary>True when the lines are regular expressions.</summary>
    bool AreRegex { get; }

    /// <summary>All lines as one input text, and whether it is a regular expression.</summary>
    (string Text, bool IsRegex) Combine();

    /// <summary>Problem of the first line that is no valid regular expression by itself; null when all are fine.</summary>
    string? Problem();
}
