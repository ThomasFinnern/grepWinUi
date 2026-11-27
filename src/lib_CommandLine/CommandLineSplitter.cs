using System.Text;

namespace CommandLine;

/// <summary>
/// Splits a command line text into words with the Windows rules (as the program's own arguments are split):
/// blanks separate words outside quotes; quotes are removed; \" is a quote in the word; backslashes are kept,
/// except 2n backslashes before a quote give n backslashes (the quote then counts as quote).
/// </summary>
public static class CommandLineSplitter
{
    /// <summary>Words of <paramref name="line"/>, e.g. /Folder="c:\my files" Search → [/Folder=c:\my files, Search].</summary>
    public static IReadOnlyList<string> Split(string line)
    {
        List<string> words = [];
        StringBuilder word = new();
        bool inWord = false;
        bool quoted = false;
        for (int index = 0; index < line.Length; index++)
        {
            char c = line[index];
            if (c == '\\')
            {
                int count = 0;
                while (index < line.Length && line[index] == '\\')
                {
                    count++;
                    index++;
                }
                if (index < line.Length && line[index] == '"')
                {
                    word.Append('\\', count / 2);
                    if (count % 2 == 1)
                    {
                        word.Append('"');
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else
                {
                    word.Append('\\', count);
                    index--;
                }
                inWord = true;
            }
            else if (c == '"')
            {
                quoted = !quoted;
                inWord = true;
            }
            else if (char.IsWhiteSpace(c) && !quoted)
            {
                if (inWord)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    inWord = false;
                }
            }
            else
            {
                word.Append(c);
                inWord = true;
            }
        }
        if (inWord)
        {
            words.Add(word.ToString());
        }
        return words;
    }
}

/// <summary>
/// Command file (old netGrepWin "CmdFile"): one or more command lines; empty lines and lines starting with "//"
/// are skipped. Running the lines is the program's job.
/// </summary>
public static class CommandFile
{
    /// <summary>The words of each command line of <paramref name="text"/> (<see cref="CommandLineSplitter"/>).</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Lines(string text) =>
        [.. text.ReplaceLineEndings("\n").Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal))
            .Select(CommandLineSplitter.Split)];
}
