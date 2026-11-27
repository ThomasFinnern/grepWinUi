using System.Globalization;
using System.Reflection;

namespace CommandLine;

/// <summary>A command found on the command line, in its order.</summary>
/// <param name="Name">Command word as declared (<see cref="CommandAttribute.Name"/>).</param>
/// <param name="Value">Its value (CmdFile="file.cmd" → "file.cmd"); null for a command without value.</param>
public sealed record CommandCall(string Name, string? Value);

/// <summary>Result of <see cref="CommandLineParser.Parse{T}"/>.</summary>
/// <typeparam name="T">Items class of the program.</typeparam>
/// <param name="Options">Items object with the given options set (others keep their start values).</param>
/// <param name="Commands">Commands in the order they were given.</param>
/// <param name="Files">Words that are neither options nor commands (e.g. files to open), and all words after "--".</param>
/// <param name="HelpRequested">True when /?, /h or /help was given.</param>
/// <param name="Errors">Unknown options and options or commands with a missing or invalid value.</param>
public sealed record CommandLineResult<T>(
    T Options,
    IReadOnlyList<CommandCall> Commands,
    IReadOnlyList<string> Files,
    bool HelpRequested,
    IReadOnlyList<string> Errors);

/// <summary>
/// Parses command line words against an items class: properties with <see cref="OptionAttribute"/> are options,
/// <see cref="CommandAttribute"/>s of the class are commands. Syntax (as in the old netGrepWin):
/// options start with "/", "-" or "--" (/Name, /Name=value, /Name="value with blanks"), names ignore case;
/// a bare word that is a declared command is a command (Search, CmdFile=file); any other word is a file;
/// "--" alone ends the options (all following words are files); /?, /h, /help ask for help. Never throws.
/// </summary>
public static class CommandLineParser
{
    /// <summary>Options that ask for the help text.</summary>
    public static IReadOnlyList<string> HelpOptions { get; } = ["?", "h", "help"];

    /// <summary>Parses <paramref name="args"/> (e.g. from <see cref="Environment.GetCommandLineArgs"/> without the exe).</summary>
    public static CommandLineResult<T> Parse<T>(IEnumerable<string> args) where T : new()
    {
        T items = new();
        Dictionary<string, OptionItem> options = OptionItems(typeof(T)).ToDictionary(item => item.Name, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, CommandAttribute> commands = CommandItems(typeof(T)).ToDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);
        List<CommandCall> calls = [];
        List<string> files = [];
        List<string> errors = [];
        bool help = false;
        bool onlyFiles = false;

        foreach (string arg in args)
        {
            if (onlyFiles)
            {
                files.Add(arg);
                continue;
            }
            if (arg == "--")
            {
                onlyFiles = true;
                continue;
            }
            if (arg.Length == 0)
            {
                continue;
            }

            if (OptionText(arg) is string optionText)
            {
                (string name, string? value) = SplitNameValue(optionText);
                if (HelpOptions.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    help = true;
                }
                else if (options.TryGetValue(name, out OptionItem? option))
                {
                    if (Convert(option, value, out object? converted, out string? problem))
                    {
                        option.Property.SetValue(items, converted);
                    }
                    else
                    {
                        errors.Add($"Option '{arg}': {problem}");
                    }
                }
                else
                {
                    errors.Add($"Unknown option '{arg}'.");
                }
                continue;
            }

            (string word, string? wordValue) = SplitNameValue(arg);
            if (commands.TryGetValue(word, out CommandAttribute? command))
            {
                if (command.ValueName is not null && string.IsNullOrEmpty(wordValue))
                {
                    errors.Add($"Command '{arg}' needs a value: {command.Name}={command.ValueName}.");
                }
                else if (command.ValueName is null && wordValue is not null)
                {
                    errors.Add($"Command '{arg}' takes no value.");
                }
                else
                {
                    calls.Add(new CommandCall(command.Name, wordValue));
                }
            }
            else
            {
                files.Add(arg);
            }
        }
        return new CommandLineResult<T>(items, calls, files, help, errors);
    }

    /// <summary>Option names of the items class <typeparamref name="T"/>, in declaration order.</summary>
    public static IReadOnlyList<string> OptionNames<T>() => [.. OptionItems(typeof(T)).Select(option => option.Name)];

    /// <summary>Command names of the items class <typeparamref name="T"/>, in declaration order.</summary>
    public static IReadOnlyList<string> CommandNames<T>() => [.. CommandItems(typeof(T)).Select(command => command.Name)];

    /// <summary>
    /// True when the option <paramref name="optionName"/> of <paramref name="items"/> was given, i.e. its value is not null
    /// (use nullable option properties). False for an unknown name.
    /// </summary>
    public static bool IsGiven<T>(T items, string optionName) =>
        OptionItems(typeof(T)).FirstOrDefault(option => string.Equals(option.Name, optionName, StringComparison.OrdinalIgnoreCase))
            is OptionItem option && option.Property.GetValue(items) is not null;

    /// <summary>An option of an items class: its name, property and help texts.</summary>
    internal sealed record OptionItem(string Name, PropertyInfo Property, OptionAttribute Attribute)
    {
        /// <summary>Property type without Nullable.</summary>
        public Type ValueType => Nullable.GetUnderlyingType(Property.PropertyType) ?? Property.PropertyType;
    }

    /// <summary>Options of <paramref name="type"/>, in declaration order.</summary>
    internal static IEnumerable<OptionItem> OptionItems(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite)
            .Select(property => (property, attribute: property.GetCustomAttribute<OptionAttribute>()))
            .Where(item => item.attribute is not null)
            .Select(item => new OptionItem(item.attribute!.Name ?? item.property.Name, item.property, item.attribute!));

    /// <summary>Commands of <paramref name="type"/>, in declaration order.</summary>
    internal static IEnumerable<CommandAttribute> CommandItems(Type type) => type.GetCustomAttributes<CommandAttribute>();

    /// <summary>The text after "/", "-" or "--" of an option word; null for other words.</summary>
    private static string? OptionText(string arg) =>
        arg.StartsWith("--", StringComparison.Ordinal) ? arg[2..]
        : arg[0] is '/' or '-' && arg.Length > 1 ? arg[1..]
        : null;

    /// <summary>"Name=value" → (Name, value without outer quotes); "Name" → (Name, null).</summary>
    private static (string Name, string? Value) SplitNameValue(string text)
    {
        int equals = text.IndexOf('=');
        if (equals < 0)
        {
            return (text, null);
        }
        string value = text[(equals + 1)..];
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            value = value[1..^1];
        }
        return (text[..equals], value);
    }

    /// <summary>Converts the value of an option to its property type; false with a problem text when it can't.</summary>
    private static bool Convert(OptionItem option, string? value, out object? converted, out string? problem)
    {
        Type type = option.ValueType;
        converted = null;
        problem = null;
        if (type == typeof(bool))
        {
            bool? flag = value is null ? true : ParseBool(value);
            converted = flag;
            problem = flag is null ? $"'{value}' is not true / false." : null;
            return flag is not null;
        }
        if (value is null)
        {
            problem = $"needs a value: /{option.Name}={HelpValueName(option)}.";
            return false;
        }
        if (type == typeof(string))
        {
            converted = value;
            return true;
        }
        if (type == typeof(int))
        {
            bool ok = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number);
            converted = number;
            problem = ok ? null : $"'{value}' is not a whole number.";
            return ok;
        }
        if (type == typeof(DateTime))
        {
            bool ok = DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date);
            converted = date;
            problem = ok ? null : $"'{value}' is not a date like 2026-11-27 or 2026-11-27T14:30.";
            return ok;
        }
        if (type.IsEnum)
        {
            bool ok = Enum.TryParse(type, value, ignoreCase: true, out object? item) && !int.TryParse(value, out _);
            converted = item;
            problem = ok ? null : $"'{value}' is not one of {string.Join(", ", Enum.GetNames(type))}.";
            return ok;
        }
        problem = $"type {type.Name} is not supported.";
        return false;
    }

    /// <summary>Accepted date formats (local time): "2026-11-27", "2026-11-27T14:30", "2026-11-27 14:30" (with seconds too).</summary>
    public static IReadOnlyList<string> DateFormatList { get; } =
        ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss"];

    private static readonly string[] DateFormats = [.. DateFormatList];

    /// <summary>true/false, yes/no, on/off, 1/0 (case ignored); null for anything else.</summary>
    public static bool? ParseBool(string value) => value.Trim().ToLowerInvariant() switch
    {
        "true" or "yes" or "on" or "1" => true,
        "false" or "no" or "off" or "0" => false,
        _ => null,
    };

    /// <summary>Value name of an option in help and error texts.</summary>
    internal static string HelpValueName(OptionItem option)
    {
        if (option.Attribute.ValueName is string name)
        {
            return name;
        }
        Type type = option.ValueType;
        return type == typeof(bool) ? "true|false"
            : type == typeof(int) ? "number"
            : type == typeof(DateTime) ? "yyyy-mm-dd"
            : type.IsEnum ? string.Join("|", Enum.GetNames(type))
            : "text";
    }
}
