using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Search;
using GrepWinUi.Core.Search;

namespace GrepWinUi.Core.Replace;

/// <summary>
/// The text put in place of each hit. After a search with "Regular expression", <c>$1</c>, <c>${1}</c> and <c>${name}</c>
/// stand for the text of a group, <c>$0</c> for the whole hit and <c>$$</c> for a dollar sign. All other text stays as typed,
/// also <c>$name</c> and the number or name of a group that doesn't exist. Else the replace string is used as it is.
/// </summary>
public sealed partial class Replacement
{
    private readonly string _text;
    private readonly bool _hasMarks;
    private readonly Lazy<LineMatcher> _matcher;

    /// <summary>Creates the replacement; the search expression is only used when the text has <c>$</c> marks.</summary>
    /// <param name="replaceString">The replace string.</param>
    /// <param name="searched">Query that found the hits (not one edited since).</param>
    public Replacement(string replaceString, SearchQuery searched)
    {
        _text = replaceString;
        _hasMarks = searched.RegularExpression && Marks().IsMatch(replaceString);
        _matcher = new Lazy<LineMatcher>(() => LineMatcher.Create(searched));
    }

    /// <summary>
    /// Line text with each hit replaced. The result keeps no groups, so the line is searched again for them; null when that
    /// does not find the same hits (e.g. a line that was cut).
    /// </summary>
    /// <exception cref="ArgumentException">The search expression is not valid.</exception>
    /// <exception cref="RegexMatchTimeoutException">The expression takes too long for this line.</exception>
    public string? InLine(LineMatch line)
    {
        if (!_hasMarks)
        {
            return Replacer.ReplaceInLine(line, _ => _text);
        }
        Dictionary<Hit, IReadOnlyList<string?>> groups = [];
        foreach (GroupedHit found in _matcher.Value.FindWithGroups(line.Text))
        {
            groups.TryAdd(found.Hit, found.Groups);
        }
        return line.Hits.All(groups.ContainsKey)
            ? Replacer.ReplaceInLine(line, hit => TextFor(line.Text.Substring(hit.Start, hit.Length), groups[hit]))
            : null;
    }

    private string TextFor(string hit, IReadOnlyList<string?> groups) => Marks().Replace(_text, mark =>
    {
        if (mark.Value == "$$")
        {
            return "$";
        }
        string name = mark.Groups["name"].Value;
        if (name == "0")
        {
            return hit;
        }
        string title = char.IsAsciiDigit(name[0]) ? LineMatcher.NumberedGroup + name : name;
        IReadOnlyList<string> titles = _matcher.Value.GroupNames;
        for (int index = 0; index < titles.Count; index++)
        {
            if (titles[index] == title)
            {
                // A group that took no part in the hit is empty.
                return groups[index] ?? "";
            }
        }
        return mark.Value;
    });

    [GeneratedRegex(@"\$(?:\$|(?<name>[0-9]+)|\{(?<name>\w+)\})", RegexOptions.CultureInvariant)]
    private static partial Regex Marks();
}
