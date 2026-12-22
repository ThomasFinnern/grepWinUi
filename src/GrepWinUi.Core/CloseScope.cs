namespace GrepWinUi.Core;

/// <summary>Which search windows a File → Close … item closes.</summary>
public enum CloseScope
{
    /// <summary>Close search view: the active one.</summary>
    Active,

    /// <summary>Close All searches.</summary>
    All,

    /// <summary>Close All but this search: all except the active one.</summary>
    AllButActive,
}

/// <summary>Chooses the windows to close.</summary>
public static class CloseChoice
{
    /// <summary>
    /// The windows to close, as a list of its own: closing one changes the list of open windows (the old program
    /// went through that list while closing). Without an active window only <see cref="CloseScope.All"/> closes any.
    /// </summary>
    /// <param name="open">All open search windows.</param>
    /// <param name="active">The active one, null when there is none.</param>
    /// <param name="scope">Which ones to close.</param>
    public static IReadOnlyList<T> Of<T>(IEnumerable<T> open, T? active, CloseScope scope) where T : class => scope switch
    {
        CloseScope.All => [.. open],
        _ when active is null => [],
        CloseScope.Active => [active],
        _ => [.. open.Where(window => !ReferenceEquals(window, active))],
    };
}
