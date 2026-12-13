using PRLab.Tools.Commands;
using PRLab.Tools.Config;

namespace PRLab.Tools.Model;

public sealed class PRToolCommandInputData
{
    public required string[] Input { get; init; }

    public string? Command { get; init; }

    public string? Target { get; init; }

    public string? FilePath { get; init; }

    public required IReadOnlyDictionary<ToolCommandOption, string?> Options { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool TargetIsAll =>
        !string.IsNullOrWhiteSpace(Target)
        && string.Equals(Target, SeedTargets.All, StringComparison.OrdinalIgnoreCase);

    public static PRToolCommandInputData FromInput(string[] args, PRToolConfig config)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(config);

        var positionalArguments = new List<string>();
        var parsedOptions = new Dictionary<ToolCommandOption, string?>();
        var optionTokens = new List<(string Alias, ToolCommandOptionDefinition Definition)>();
        var errors = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (!config.OptionAliases.TryGetValue(argument, out var definition))
            {
                if (HasOptionPrefix(argument))
                {
                    errors.Add($"Unknown option '{argument}'.");
                }
                else
                {
                    positionalArguments.Add(argument);
                }

                continue;
            }

            optionTokens.Add((argument, definition));
            string? value = null;
            if (definition.RequiresValue)
            {
                if (index + 1 < args.Length &&
                    !HasOptionPrefix(args[index + 1]) &&
                    !config.OptionAliases.ContainsKey(args[index + 1]))
                {
                    value = args[++index];
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    errors.Add($"Option '{argument}' requires a value.");
                    continue;
                }
            }

            parsedOptions.TryAdd(definition.Option, value);
        }

        var command = GetPositionalArgument(positionalArguments, config.CommandIndex);
        string? target = null;
        string? filePath = null;
        if (PRToolCommandHelper.TryGetCommand(command, config, out var commandValue))
        {
            foreach (var (alias, definition) in optionTokens)
            {
                if (!definition.SupportedCommands.Contains(commandValue))
                {
                    errors.Add($"Option '{alias}' is not supported by command '{command}'.");
                }
            }

            switch (commandValue)
            {
                case ToolCommands.Seed:
                case ToolCommands.ShowWorkout:
                    target = GetPositionalArgument(positionalArguments, config.TargetIndex);
                    break;
                case ToolCommands.Export:
                    target = GetPositionalArgument(positionalArguments, config.TargetIndex);
                    filePath = GetPositionalArgument(positionalArguments, config.FilePathIndex);
                    break;
                case ToolCommands.ImportWorkout:
                    filePath = GetPositionalArgument(positionalArguments, config.TargetIndex);
                    break;
            }
        }

        return new PRToolCommandInputData
        {
            Input = args,
            Command = command,
            Target = target,
            FilePath = filePath,
            Options = parsedOptions.AsReadOnly(),
            Errors = errors.AsReadOnly()
        };
    }

    public bool HasOption(ToolCommandOption option) => Options.ContainsKey(option);

    public string? GetOptionValue(ToolCommandOption option) => Options.GetValueOrDefault(option);

    public bool IsValid() => Input.Length > 0 && HasCommand() && Errors.Count == 0;

    public bool HasCommand() => !string.IsNullOrWhiteSpace(Command);

    public bool IsValidForSeed() => IsValid() && !string.IsNullOrWhiteSpace(Target);

    public bool IsValidForExport() => IsValid() && !string.IsNullOrWhiteSpace(Target);

    public bool IsValidForWorkoutImport() => IsValid() && !string.IsNullOrWhiteSpace(FilePath);

    private static bool HasOptionPrefix(string argument) => argument.StartsWith("--", StringComparison.Ordinal);

    private static string? GetPositionalArgument(IReadOnlyList<string> arguments, int index) =>
        index >= 0 && index < arguments.Count ? arguments[index] : null;
}
