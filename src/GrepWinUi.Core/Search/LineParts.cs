using System.Globalization;
using System.Text.RegularExpressions;
using GrepWinUi.Core.AppData.Search;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Parts of a line that are searched: "Only in columns" (character positions) or "Only in fields" (parts between a
/// separator), both given as numbers and ranges from 1, e.g. <c>2, 4-5, 9-</c> (<c>9-</c> = up to the end).
/// </summary>
public sealed class LineParts
{
    /// <summary>Word for a tab in the separator input.</summary>
    public const string Tab = "Tab";

    /// <summary>Word for a blank in the separator input; several blanks in a row count as one separator.</summary>
    public const string Blank = "Blank";

    /// <summary>Separators offered in the dialog.</summary>
    public static IReadOnlyList<string> CommonSeparators { get; } = [";", ",", Tab, "|", Blank];

    private readonly IReadOnlyList<(int From, int To)> _ranges;
    private readonly char? _separator;

    private LineParts(IReadOnlyList<(int From, int To)> ranges, char? separator)
    {
        _ranges = ranges;
        _separator = separator;
    }

    /// <summary>The parts chosen in <paramref name="query"/>; null when whole lines are searched.</summary>
    /// <exception cref="ArgumentException">An input is not valid (<see cref="Problem"/>).</exception>
    public static LineParts? Create(SearchQuery query)
    {
        if (Problem(query) is string problem)
        {
            throw new ArgumentException(problem);
        }
        return query.OnlyInColumns ? new LineParts(Ranges(query.Columns)!, null)
            : query.OnlyInFields ? new LineParts(Ranges(query.Fields)!, Separator(query.FieldSeparator))
            : null;
    }

    /// <summary>Like <see cref="Create"/>, for showing results: null also when an input is not valid.</summary>
    public static LineParts? ForDisplay(SearchQuery query) => Problem(query) is null ? Create(query) : null;

    /// <summary>Text when the inputs of a ticked option are not valid, or both options are ticked; else null.</summary>
    public static string? Problem(SearchQuery query) =>
        query.OnlyInColumns && query.OnlyInFields ? "\"Only in columns\" and \"Only in fields\" can't be used together."
        : query.OnlyInColumns && Ranges(query.Columns) is null ? $"\"Only in columns\": '{query.Columns}' is not valid. Example: 10-20, 35-"
        : query.OnlyInFields && Ranges(query.Fields) is null ? $"\"Only in fields\": '{query.Fields}' is not valid. Example: 2, 4-5"
        : query.OnlyInFields && Separator(query.FieldSeparator) is null ? $"\"Only in fields\": the separator must be one character, {Tab} or {Blank}."
        : null;

    /// <summary>Start and length of the searched parts of a line, left to right. A part the line doesn't have is left out.</summary>
    public IEnumerable<(int Start, int Length)> Of(string line) =>
        _separator is char separator ? FieldsOf(line, separator) : ColumnsOf(line);

    /// <summary>
    /// Numbers and ranges, parted by comma, ";" or blank; sorted, overlapping ones joined. Null when a part is not
    /// valid (no number, 0, end before start) or there is none.
    /// </summary>
    public static IReadOnlyList<(int From, int To)>? Ranges(string text)
    {
        List<(int From, int To)> ranges = [];
        // Blanks inside a range belong to it: "4 - 5".
        string joined = Regex.Replace(text, @"\s*-[ \t]*(?=\d)|\s+-", "-");
        foreach (string part in joined.Split([',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            string[] ends = part.Split('-');
            if (ends.Length > 2 || Number(ends[0]) is not int from)
            {
                return null;
            }
            int? to = ends.Length == 1 ? from : ends[1].Length == 0 ? int.MaxValue : Number(ends[1]);
            if (to is not int last || last < from)
            {
                return null;
            }
            ranges.Add((from, last));
        }
        if (ranges.Count == 0)
        {
            return null;
        }

        ranges.Sort();
        List<(int From, int To)> merged = [ranges[0]];
        foreach ((int from, int to) in ranges.Skip(1))
        {
            if (from <= merged[^1].To)
            {
                merged[^1] = (merged[^1].From, Math.Max(merged[^1].To, to));
            }
            else
            {
                merged.Add((from, to));
            }
        }
        return merged;
    }

    /// <summary>Separator character of an input: one character, "Tab" or "Blank"; else null.</summary>
    public static char? Separator(string text)
    {
        string trimmed = text.Trim();
        return text.Length == 1 ? text[0]
            : trimmed.Equals(Tab, StringComparison.OrdinalIgnoreCase) || trimmed == "\\t" ? '\t'
            : trimmed.Equals(Blank, StringComparison.OrdinalIgnoreCase) ? ' '
            : trimmed.Length == 1 ? trimmed[0]
            : null;
    }

    private static int? Number(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0 ? number : null;

    private IEnumerable<(int Start, int Length)> ColumnsOf(string line)
    {
        foreach ((int from, int to) in _ranges)
        {
            if (from <= line.Length)
            {
                yield return (from - 1, Math.Min(to, line.Length) - from + 1);
            }
        }
    }

    /// <summary>
    /// A field that starts with a double quote ends at the closing one ("" inside is a normal quote), so separators
    /// inside don't count; the quotes around it are not searched.
    /// </summary>
    private IEnumerable<(int Start, int Length)> FieldsOf(string line, char separator)
    {
        int position = separator == ' ' ? SkipBlanks(line, 0) : 0;
        for (int number = 1; number <= _ranges[^1].To; number++)
        {
            int closing = ClosingQuote(line, position);
            int end = line.IndexOf(separator, closing >= 0 ? closing + 1 : position);
            if (end < 0)
            {
                end = line.Length;
            }
            if (_ranges.Any(range => number >= range.From && number <= range.To))
            {
                yield return closing == end - 1 && closing > position
                    ? (position + 1, closing - position - 1)
                    : (position, end - position);
            }
            if (end == line.Length)
            {
                yield break;
            }
            position = separator == ' ' ? SkipBlanks(line, end) : end + 1;
            if (separator == ' ' && position == line.Length)
            {
                yield break;
            }
        }
    }

    /// <summary>Index of the quote that closes the one at <paramref name="start"/>; -1 without one.</summary>
    private static int ClosingQuote(string line, int start)
    {
        if (start >= line.Length || line[start] != '"')
        {
            return -1;
        }
        for (int index = line.IndexOf('"', start + 1); index >= 0; index = index + 2 <= line.Length ? line.IndexOf('"', index + 2) : -1)
        {
            if (index + 1 == line.Length || line[index + 1] != '"')
            {
                return index;
            }
        }
        return -1;
    }

    private static int SkipBlanks(string line, int start)
    {
        while (start < line.Length && line[start] == ' ')
        {
            start++;
        }
        return start;
    }
}
