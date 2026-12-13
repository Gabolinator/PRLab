using PRLab.Domain.Utilities.Interface;
using PRLab.Tools.Commands;
using PRLab.Tools.Model;
using PRLab.Tools.Commands.WorkoutImport;

namespace PRLab.Tools;

public sealed class ToolCommandHandler(
    IAppLogger logger,
    ToolCommandUsageLogger usageLogger,
    SeedToolCommandHandler seedToolCommandHandler,
    ExportSeedToolCommandHandler exportSeedToolCommandHandler,
    ImportWorkoutCommandHandler importWorkoutCommandHandler,
    ShowWorkoutCommandHandler showWorkoutCommandHandler)
{
    public async Task HandleAsync(PRToolCommandInputData inputData, PRToolConfig config)
    {
        if (inputData.Errors.Count > 0)
        {
            foreach (var error in inputData.Errors)
            {
                logger.LogWarning(error);
            }

            usageLogger.PrintUsage();
            return;
        }

        if (!inputData.IsValid())
        {
            logger.LogWarning("Input is Invalid");
            usageLogger.PrintUsage();
            return;
        }

        if (!PRToolCommandHelper.TryGetCommand(inputData.Command, config, out var command))
        {
            logger.LogWarning($"Unknown command: {inputData.Command}");
            usageLogger.PrintUsage();
            return;
        }

        if (inputData.HasOption(ToolCommandOption.Verbose))
        {
            logger.EnableAllLevels();
        }

        switch (command)
        {
            case ToolCommands.Seed:
                await seedToolCommandHandler.HandleSeedAsync(inputData, config);
                return;

            case ToolCommands.Export:
                await exportSeedToolCommandHandler.HandleExportSeedAsync(inputData, config);
                return;
            case ToolCommands.ImportWorkout:
                await importWorkoutCommandHandler.HandleAsync(
                    inputData);
                return;

            case ToolCommands.ShowWorkout:
                await showWorkoutCommandHandler.HandleAsync(inputData);
                return;

            default:
                logger.Log($"Unknown command: {command}");
                usageLogger.PrintUsage();
                return;
        }
    }
}
