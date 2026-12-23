using System.Text.RegularExpressions;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Replace;

/// <summary>The first line that would be changed, for the replace dialog.</summary>
/// <param name="Before">The line now, from shortly before its first hit; empty when there is none.</param>
/// <param name="After">The same part of the line after the replace, or why there is no preview.</param>
public sealed record ReplacePreview(string Before, string After)
{
    /// <summary>Characters shown before the first hit.</summary>
    public const int KeepBeforeHit = 20;

    /// <summary>
    /// Preview with the first line with hits of <paramref name="result"/> (not inside a ZIP file, these are never changed).
    /// Never throws.
    /// </summary>
    public static ReplacePreview Of(SearchResult result, string replaceString)
    {
        LineMatch? line = result.Files.Where(file => !ZipFiles.IsInside(file.Path))
            .SelectMany(file => file.Lines).FirstOrDefault(each => each.Hits.Count > 0);
        if (line is null)
        {
            return new ReplacePreview("", "There is no hit that can be replaced.");
        }
        int first = line.Hits.Min(hit => hit.Start);
        // The text before the first hit is the same in both lines, so both are cut at the same place.
        int blanks = line.Text.Length - line.Text.TrimStart().Length;
        int start = first - KeepBeforeHit > blanks ? first - KeepBeforeHit : Math.Min(blanks, first);
        string Part(string text) => (start > blanks ? LongLines.CutMark : "") + text[start..];
        try
        {
            string? after = new Replacement(replaceString, result.Query).InLine(line);
            return new ReplacePreview(Part(line.Text), after is null ? "No preview: this line is too long." : Part(after));
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            return new ReplacePreview(Part(line.Text), "No preview: " + ex.Message);
        }
    }
}
