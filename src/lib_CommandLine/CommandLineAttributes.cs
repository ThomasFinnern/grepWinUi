namespace CommandLine;

/// <summary>
/// Marks a property of an items class as command line option "/Name" (name = property name, or <see cref="Name"/>).
/// Supported types: string, bool, int, DateTime (yyyy-mm-dd, optional time) and enums, best nullable
/// (null = option not given).
/// </summary>
/// <param name="description">Help text of the option.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class OptionAttribute(string description) : Attribute
{
    /// <summary>Help text of the option.</summary>
    public string Description { get; } = description;

    /// <summary>Option name if it differs from the property name.</summary>
    public string? Name { get; init; }

    /// <summary>Name of the value in the help text (default from the type: text, number, true|false, enum names).</summary>
    public string? ValueName { get; init; }
}

/// <summary>
/// Declares a command of an items class: a bare word on the command line, e.g. "Search", or with
/// <see cref="ValueName"/> a word with a value, e.g. CmdFile="file.cmd". Commands are kept in their order.
/// </summary>
/// <param name="name">Command word (case is ignored when parsing).</param>
/// <param name="description">Help text of the command.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class CommandAttribute(string name, string description) : Attribute
{
    /// <summary>Command word.</summary>
    public string Name { get; } = name;

    /// <summary>Help text of the command.</summary>
    public string Description { get; } = description;

    /// <summary>Name of the value the command needs (e.g. "file"); null: the command takes no value.</summary>
    public string? ValueName { get; init; }
}
