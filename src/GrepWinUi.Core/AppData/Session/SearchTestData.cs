using SaveAndLoad;

namespace GrepWinUi.Core.AppData.Session;

/// <summary>Sample text of Tools → Test search string, kept for the next time. Saved as SearchTest.json.</summary>
public sealed class SearchTestData : IStorable
{
    /// <inheritdoc/>
    public static string FileName => "SearchTest.json";

    /// <summary>A longer text is not saved.</summary>
    public const int MaxLength = 1_000_000;

    /// <summary>The sample text.</summary>
    public string SampleText { get; set; } = "";
}
