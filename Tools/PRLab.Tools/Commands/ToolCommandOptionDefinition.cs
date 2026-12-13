namespace PRLab.Tools.Commands;

public sealed record ToolCommandOptionDefinition(
    ToolCommandOption Option,
    IReadOnlyList<string> Aliases,
    bool RequiresValue,
    IReadOnlyList<ToolCommands> SupportedCommands);
