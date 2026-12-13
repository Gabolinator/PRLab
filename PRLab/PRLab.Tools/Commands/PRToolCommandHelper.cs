using PRLab.Tools.Model;

namespace PRLab.Tools.Commands;

public enum ToolCommands
{
    Seed,
    Export,
    ImportWorkout,
    ShowWorkout
}

public static class PRToolCommandHelper
{
    public static readonly IReadOnlyDictionary<ToolCommands, string> CommandAliases =
        new Dictionary<ToolCommands, string>
        {
            [ToolCommands.Seed] = "seed",
            [ToolCommands.Export] = "export-seed",
            [ToolCommands.ImportWorkout] = "import-workout",
            [ToolCommands.ShowWorkout] = "show-workout"
        };

    private static readonly ToolCommandOptionDefinition[] OptionDefinitions =
    [
        new(ToolCommandOption.Verbose, ["--verbose"], false, [ToolCommands.Seed, ToolCommands.Export, ToolCommands.ImportWorkout, ToolCommands.ShowWorkout]),
        new(ToolCommandOption.ForceReseed, ["--force-reseed", "--full-reseed", "--reseed"], false, [ToolCommands.Seed]),
        new(ToolCommandOption.Profile, ["--profile"], true, [ToolCommands.ImportWorkout]),
        new(ToolCommandOption.Persist, ["--persist"], false, [ToolCommands.ImportWorkout])
    ];

    public static IReadOnlyDictionary<string, ToolCommandOptionDefinition> GetOptionAliases() =>
        OptionDefinitions
            .SelectMany(definition => definition.Aliases.Select(alias => (Alias: alias, Definition: definition)))
            .ToDictionary(entry => entry.Alias, entry => entry.Definition, StringComparer.OrdinalIgnoreCase);

    public static string GetPrimaryOptionAlias(ToolCommandOption option) =>
        OptionDefinitions.Single(definition => definition.Option == option).Aliases[0];

    public static IReadOnlyDictionary<string, ToolCommands> GetCommandAliases(
        IReadOnlyCollection<ToolCommands> availableCommands)
    {
        var aliases = new Dictionary<string, ToolCommands>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var command in availableCommands)
        {
            if (!CommandAliases.TryGetValue(
                    command,
                    out var commandAlias))
            {
                continue;
            }

            aliases[commandAlias] = command;
        }

        return aliases;
    }

    public static bool TryGetCommand(
        string? command,
        PRToolConfig config,
        out ToolCommands commandValue)
    {
        commandValue = default;

        if (string.IsNullOrWhiteSpace(command))
        {
            return false;
        }

        return config.CommandAliases.TryGetValue(
            command.Trim(),
            out commandValue);
    }
}
