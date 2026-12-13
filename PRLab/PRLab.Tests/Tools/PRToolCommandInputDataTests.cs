using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.Utilities;
using PRLab.Tools;
using PRLab.Tools.Commands;
using PRLab.Tools.Config;
using PRLab.Tools.Model;

namespace PRLab.Tests.Tools;

public sealed class PRToolCommandInputDataTests
{
    private static readonly PRToolConfig Config = PRToolConfig.FromOptions(new PRToolOptions
    {
        Commands = [ToolCommands.Seed, ToolCommands.Export, ToolCommands.ImportWorkout, ToolCommands.ShowWorkout]
    });

    [Theory]
    [InlineData("--force-reseed")]
    [InlineData("--full-reseed")]
    [InlineData("--RESEED")]
    public void SeedAliasesAreBooleanFlagsThatLeaveTheTargetInPlace(string alias)
    {
        var input = PRToolCommandInputData.FromInput(["seed", alias, "all", "--verbose"], Config);

        Assert.True(input.IsValidForSeed());
        Assert.True(input.TargetIsAll);
        Assert.True(input.HasOption(ToolCommandOption.Verbose));
        Assert.True(input.HasOption(ToolCommandOption.ForceReseed));
        Assert.Null(input.GetOptionValue(ToolCommandOption.ForceReseed));
        Assert.False(input.HasOption(ToolCommandOption.Persist));
    }

    [Fact]
    public void ExportKeepsTheTargetAndFilePathWithInterleavedFlags()
    {
        var input = PRToolCommandInputData.FromInput(
            ["export-seed", "--verbose", "equipment", "exports/My Equipment.json"], Config);

        Assert.True(input.IsValidForExport());
        Assert.Equal("equipment", input.Target);
        Assert.Equal("exports/My Equipment.json", input.FilePath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ImportConsumesOnlyTheProfileValue(bool persist)
    {
        string[] arguments = persist
            ? ["import-workout", "--persist", "--PROFILE", "crossfit-coach", "Training Sheet.xlsx"]
            : ["import-workout", "--PROFILE", "crossfit-coach", "Training Sheet.xlsx"];
        var input = PRToolCommandInputData.FromInput(arguments, Config);

        Assert.True(input.IsValidForWorkoutImport());
        Assert.Equal("Training Sheet.xlsx", input.FilePath);
        Assert.Equal("crossfit-coach", input.GetOptionValue(ToolCommandOption.Profile));
        Assert.Equal(persist, input.HasOption(ToolCommandOption.Persist));
    }

    [Fact]
    public void PreservesTheFirstValueForDuplicateProfileOptions()
    {
        var input = PRToolCommandInputData.FromInput(
            ["import-workout", "Training.xlsx", "--profile", "first", "--profile", "second"], Config);

        Assert.True(input.IsValidForWorkoutImport());
        Assert.Equal("first", input.GetOptionValue(ToolCommandOption.Profile));
    }

    [Theory]
    [InlineData(" ", false)]
    [InlineData("--persist", true)]
    public void ReportsMissingValuesAndStillParsesFollowingFlags(string nextArgument, bool persist)
    {
        var input = PRToolCommandInputData.FromInput(["import-workout", "Training.xlsx", "--profile", nextArgument], Config);

        Assert.Equal("Option '--profile' requires a value.", Assert.Single(input.Errors));
        Assert.Equal(persist, input.HasOption(ToolCommandOption.Persist));
        Assert.False(input.IsValidForWorkoutImport());
        Assert.False(input.HasOption(ToolCommandOption.Profile));
    }

    [Fact]
    public void ReportsARequiredValueMissingAtTheEnd()
    {
        var input = PRToolCommandInputData.FromInput(["import-workout", "Training.xlsx", "--profile"], Config);

        Assert.Equal("Option '--profile' requires a value.", Assert.Single(input.Errors));
        Assert.False(input.IsValid());
    }

    [Theory]
    [InlineData("seed", "equipment", "--persist")]
    [InlineData("export-seed", "equipment", "--reseed")]
    [InlineData("import-workout", "Training.xlsx", "--full-reseed")]
    [InlineData("show-workout", "71dd13f0-5c2d-49c8-a6d5-cdf9925fd6c5", "--persist")]
    public void ReportsOptionsThatTheCommandDoesNotSupport(string command, string target, string option)
    {
        var input = PRToolCommandInputData.FromInput([command, target, option], Config);

        Assert.Equal($"Option '{option}' is not supported by command '{command}'.", Assert.Single(input.Errors));
        Assert.False(input.IsValid());
    }

    [Fact]
    public void UnknownOptionDoesNotConsumeTheNextArgument()
    {
        var input = PRToolCommandInputData.FromInput(["seed", "--unknown", "equipment"], Config);

        Assert.Equal("equipment", input.Target);
        Assert.Equal("Unknown option '--unknown'.", Assert.Single(input.Errors));
        Assert.False(input.IsValid());
    }

    [Fact]
    public void ShowWorkoutParsesItsIdFromTheTargetPosition()
    {
        var workoutId = Guid.NewGuid().ToString();
        var input = PRToolCommandInputData.FromInput(["SHOW-WORKOUT", "--verbose", workoutId], Config);

        Assert.True(PRToolCommandHelper.TryGetCommand(input.Command, Config, out var command));
        Assert.Equal(ToolCommands.ShowWorkout, command);
        Assert.Equal(workoutId, input.Target);
        Assert.Null(input.FilePath);
        Assert.True(input.HasOption(ToolCommandOption.Verbose));
        Assert.Empty(input.Errors);
    }

    [Fact]
    public async Task RoutesValidSeedAndExportCommandsWithTheirExpectedArguments()
    {
        var seeder = new RecordingSeeder();
        var exporter = new RecordingExporter();
        using var services = new ServiceCollection()
            .AddSingleton<IDataSeeder>(seeder)
            .AddSingleton<ISeedDataExportOrchestrator>(exporter)
            .BuildServiceProvider();
        var logger = new PRLabLogger();
        var usage = new ToolCommandUsageLogger(services, logger);
        var exportHandler = new ExportSeedToolCommandHandler(services, logger, usage);
        var seedHandler = new SeedToolCommandHandler(services, logger, usage, exportHandler);
        var handler = new ToolCommandHandler(logger, usage, seedHandler, exportHandler, null!, null!);
        var outputPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");

        await handler.HandleAsync(PRToolCommandInputData.FromInput(["seed", "--verbose", "equipment"], Config), Config);
        await handler.HandleAsync(PRToolCommandInputData.FromInput(["export-seed", "equipment", "--verbose", outputPath], Config), Config);

        Assert.Equal(EntityType.Equipment, Assert.Single(seeder.Entities!));
        Assert.Equal(SeedExecutionOptions.Default, seeder.Options);
        Assert.Equal(("equipment", outputPath), exporter.Request);
    }

    [Fact]
    public async Task RejectsUnsupportedOptionsBeforeDispatch()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var logger = new PRLabLogger();
        var usage = new ToolCommandUsageLogger(services, logger);
        var handler = new ToolCommandHandler(logger, usage, null!, null!, null!, null!);
        var input = PRToolCommandInputData.FromInput(["seed", "equipment", "--persist"], Config);

        await handler.HandleAsync(input, Config);
    }

    private sealed class RecordingSeeder : IDataSeeder
    {
        public IReadOnlySet<EntityType> EntitySeederTypes => BaseEntitySeederTypes;
        public IReadOnlySet<EntityType> BaseEntitySeederTypes { get; } = new HashSet<EntityType> { EntityType.Equipment };
        public IReadOnlyCollection<EntityType>? Entities { get; private set; }
        public SeedExecutionOptions? Options { get; private set; }

        public Task<IReadOnlyList<SeedResult>> SeedAsync(
            IReadOnlyCollection<EntityType>? entities = null,
            SeedExecutionOptions? options = null,
            CancellationToken ct = default)
        {
            Entities = entities;
            Options = options;
            return Task.FromResult<IReadOnlyList<SeedResult>>([]);
        }
    }

    private sealed class RecordingExporter : ISeedDataExportOrchestrator
    {
        public (string Target, string? Path) Request { get; private set; }

        public Task ExportAsync(string target, string? filePath = null, CancellationToken ct = default)
        {
            Request = (target, filePath);
            return Task.CompletedTask;
        }

        public IReadOnlySet<string> GetSupportedTargets() => new HashSet<string> { "equipment" };

        public Task ExportAllAsync(string? filePath = null, CancellationToken ct = default) => throw new NotSupportedException();

        public string GetDefaultFilePath(string target) => throw new NotSupportedException();
    }
}
