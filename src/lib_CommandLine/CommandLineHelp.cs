using System.Text;

namespace CommandLine;

/// <summary>Help text of an items class: options and commands in two aligned columns (as the old HelpCommands.txt).</summary>
public static class CommandLineHelp
{
    /// <summary>
    /// Help text: the help options, the options of <typeparamref name="T"/> ("/Name=value", a bool as
    /// "/Name[=true|false]"), its commands, and a note about files and "--".
    /// </summary>
    public static string Text<T>()
    {
        List<(string Left, string Right)> options =
        [
            ("/?  /h  /help", "Show this help"),
            .. CommandLineParser.OptionItems(typeof(T)).Select(option =>
                (option.ValueType == typeof(bool)
                    ? $"/{option.Name}[={CommandLineParser.HelpValueName(option)}]"
                    : $"/{option.Name}={CommandLineParser.HelpValueName(option)}",
                 option.Attribute.Description)),
        ];
        List<(string Left, string Right)> commands =
        [
            .. CommandLineParser.CommandItems(typeof(T)).Select(command =>
                (command.ValueName is null ? command.Name : $"{command.Name}={command.ValueName}", command.Description)),
        ];
        int width = options.Concat(commands).Max(row => row.Left.Length) + 2;

        StringBuilder text = new();
        text.AppendLine("Options (start with / or -, names ignore case, values with blanks in quotes):");
        AppendRows(text, options, width);
        if (commands.Count > 0)
        {
            text.AppendLine("Commands (run in the given order):");
            AppendRows(text, commands, width);
        }
        text.Append("Other words are file names; -- ends the options (all following words are file names).");
        return text.ToString();
    }

    private static void AppendRows(StringBuilder text, List<(string Left, string Right)> rows, int width)
    {
        foreach ((string left, string right) in rows)
        {
            text.Append("   ").Append(left.PadRight(width)).AppendLine(right);
        }
    }
}
