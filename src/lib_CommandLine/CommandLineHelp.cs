using System.Text;

namespace CommandLine;

/// <summary>Kind of a help row.</summary>
public enum HelpRowKind
{
    /// <summary>An option ("/Name").</summary>
    Option,

    /// <summary>A command (bare word).</summary>
    Command,
}

/// <summary>One option or command for help lists and the help text.</summary>
/// <param name="Kind">Option or command.</param>
/// <param name="Name">"/Name" for an option, the word for a command; the help options as "/?  /h  /help".</param>
/// <param name="Parameter">Value part as written after the name: "=text", "[=true|false]", "=file", or "" without value.</param>
/// <param name="Description">Help text.</param>
public sealed record HelpRow(HelpRowKind Kind, string Name, string Parameter, string Description);

/// <summary>Help of an items class: rows for lists, and a text with options and commands in two aligned columns.</summary>
public static class CommandLineHelp
{
    /// <summary>Note on the syntax shown with the help.</summary>
    public const string SyntaxNote =
        "Options start with / or - (also --), names ignore case, values with blanks in quotes. Commands run in the given order. "
        + "Other words are file names; -- ends the options (all following words are file names).";

    /// <summary>
    /// The help options, the options of <typeparamref name="T"/> ("=value", a bool as "[=true|false]") and its commands
    /// ("=value" only when the command takes one), in declaration order.
    /// </summary>
    public static IReadOnlyList<HelpRow> Rows<T>() =>
    [
        new HelpRow(HelpRowKind.Option, "/?  /h  /help", "", "Show this help"),
        .. CommandLineParser.OptionItems(typeof(T)).Select(option => new HelpRow(
            HelpRowKind.Option,
            "/" + option.Name,
            option.ValueType == typeof(bool)
                ? $"[={CommandLineParser.HelpValueName(option)}]"
                : $"={CommandLineParser.HelpValueName(option)}",
            option.Attribute.Description)),
        .. CommandLineParser.CommandItems(typeof(T)).Select(command => new HelpRow(
            HelpRowKind.Command,
            command.Name,
            command.ValueName is null ? "" : $"={command.ValueName}",
            command.Description)),
    ];

    /// <summary>Help text: options, commands (from <see cref="Rows{T}"/>) and the syntax note.</summary>
    public static string Text<T>()
    {
        IReadOnlyList<HelpRow> rows = Rows<T>();
        int width = rows.Max(row => row.Name.Length + row.Parameter.Length) + 2;

        StringBuilder text = new();
        text.AppendLine("Options:");
        AppendRows(text, rows.Where(row => row.Kind == HelpRowKind.Option), width);
        if (rows.Any(row => row.Kind == HelpRowKind.Command))
        {
            text.AppendLine("Commands:");
            AppendRows(text, rows.Where(row => row.Kind == HelpRowKind.Command), width);
        }
        text.Append(SyntaxNote);
        return text.ToString();
    }

    private static void AppendRows(StringBuilder text, IEnumerable<HelpRow> rows, int width)
    {
        foreach (HelpRow row in rows)
        {
            text.Append("   ").Append((row.Name + row.Parameter).PadRight(width)).AppendLine(row.Description);
        }
    }
}
