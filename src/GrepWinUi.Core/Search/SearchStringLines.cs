using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace GrepWinUi.Core.Search;

/// <summary>
/// Several search strings, one per line ↔ one search string: a line of a file is found when it contains at least one
/// of them. More than one string becomes a regular expression with "|" (e.g. <c>TODO|foo\(bar\)</c>).
/// </summary>
/// <param name="Lines">The search strings.</param>
/// <param name="AreRegex">True when the lines are regular expressions, false for plain text.</param>
public sealed record SearchStringLines(IReadOnlyList<string> Lines, bool AreRegex) : ILineList
{
    private const string SpecialCharacters = @"\*+?|{[()^$.";

    /// <summary>
    /// One search string for all lines, and whether "Regular expression" is needed for it. Blank lines and
    /// duplicates are left out. Plain lines are escaped, longer ones first (so "foobar" wins over "foo"); a single
    /// plain line stays plain text.
    /// </summary>
    public (string Text, bool IsRegex) Combine()
    {
        List<string> used = [.. Lines.Where(line => !string.IsNullOrWhiteSpace(line)).Distinct(StringComparer.Ordinal)];
        return used.Count == 0 ? ("", AreRegex)
            : AreRegex ? (string.Join('|', used), true)
            : used.Count == 1 ? (used[0], false)
            : (string.Join('|', used.OrderByDescending(line => line.Length).Select(Escape)), true);
    }

    /// <summary>
    /// Splits a search string back into lines: a regular expression at each "|" outside of brackets, as plain text
    /// when no part uses special characters. Plain text is one line.
    /// </summary>
    public static SearchStringLines Split(string searchString, bool regularExpression)
    {
        if (searchString.Length == 0)
        {
            return new SearchStringLines([], AreRegex: false);
        }
        if (!regularExpression)
        {
            return new SearchStringLines([searchString], AreRegex: false);
        }

        IReadOnlyList<string> parts = SplitRegex(searchString);
        List<string> plain = [];
        foreach (string part in parts)
        {
            if (!TryUnescape(part, out string? text))
            {
                return new SearchStringLines(parts, AreRegex: true);
            }
            plain.Add(text);
        }
        return new SearchStringLines(plain, AreRegex: false);
    }

    /// <summary>Problem of the first line that is no valid regular expression by itself; null when all are fine.</summary>
    public string? Problem() => AreRegex ? RegexProblem(Lines) : null;

    /// <summary>Problem of the first line that is no valid regular expression; null when all are fine (blank lines too).</summary>
    internal static string? RegexProblem(IReadOnlyList<string> lines)
    {
        foreach (string line in lines.Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            if (LineMatcher.RegexError(line) is string error)
            {
                return $"'{line}': {error}";
            }
        }
        return null;
    }

    /// <summary>Escapes the special characters of regular expressions (blanks stay readable, unlike Regex.Escape).</summary>
    private static string Escape(string text)
    {
        StringBuilder escaped = new(text.Length + 8);
        foreach (char c in text)
        {
            if (SpecialCharacters.Contains(c))
            {
                escaped.Append('\\');
            }
            escaped.Append(c);
        }
        return escaped.ToString();
    }

    /// <summary>Plain text of an expression that only has escaped special characters; false when it uses any (e.g. \d or .*).</summary>
    private static bool TryUnescape(string pattern, [NotNullWhen(true)] out string? text)
    {
        text = null;
        StringBuilder plain = new(pattern.Length);
        for (int index = 0; index < pattern.Length; index++)
        {
            char c = pattern[index];
            if (c == '\\')
            {
                index++;
                if (index >= pattern.Length || LineMatcher.IsWordChar(pattern[index]))
                {
                    return false;
                }
                c = pattern[index];
            }
            else if (SpecialCharacters.Contains(c))
            {
                return false;
            }
            plain.Append(c);
        }
        text = plain.ToString();
        return true;
    }

    /// <summary>
    /// Parts of a regular expression at each "|" outside of brackets; the whole expression when a part is blank
    /// (combining would drop it).
    /// </summary>
    internal static IReadOnlyList<string> SplitRegex(string pattern)
    {
        List<string> parts = SplitAlternatives(pattern);
        return parts.Any(string.IsNullOrWhiteSpace) ? [pattern] : parts;
    }

    private static List<string> SplitAlternatives(string pattern)
    {
        List<string> parts = [];
        int start = 0;
        int depth = 0;
        int classStart = -1;
        for (int index = 0; index < pattern.Length; index++)
        {
            char c = pattern[index];
            if (c == '\\')
            {
                index++;
            }
            else if (classStart >= 0)
            {
                // "]" directly after "[" or "[^" is a normal character of the class.
                bool first = index == classStart + 1 || (index == classStart + 2 && pattern[classStart + 1] == '^');
                if (c == ']' && !first)
                {
                    classStart = -1;
                }
            }
            else if (c == '[')
            {
                classStart = index;
            }
            else if (c is '(' or ')')
            {
                depth += c == '(' ? 1 : -1;
            }
            else if (c == '|' && depth == 0)
            {
                parts.Add(pattern[start..index]);
                start = index + 1;
            }
        }
        parts.Add(pattern[start..]);
        return parts;
    }
}
