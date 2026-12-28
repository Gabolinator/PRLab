using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Formatting.Options;
using PRLab.Formatting.Services;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Common.Logging;
using PRLab.Tools.Model;

namespace PRLab.Tools.Commands;

public sealed class ShowWorkoutCommandHandler(
    IWorkoutRepository workoutRepository,
    IEquipmentRepository equipmentRepository,
    ICurrentUserService userService,
    IWorkoutFormattingService formattingService,
    IAppLogger logger)
{
    public async Task HandleAsync(PRToolCommandInputData inputData, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(inputData);
        ct.ThrowIfCancellationRequested();

        var context = nameof(ShowWorkoutCommandHandler);
        if (!inputData.IsValid() || !Guid.TryParse(inputData.Target, out var id) || id == Guid.Empty)
        {
            logger.LogWarning(context, "Supply a valid Workout ID (a non-empty GUID).");
            return;
        }

        var workoutId = WorkoutId.FromGuid(id);
        try
        {
            var user = await userService.GetCurrentUserAsync(ct);
            if (user is null)
            {
                logger.LogWarning(context, "Could not resolve the current user.");
                return;
            }

            var workout = await workoutRepository.GetByIdAsync(workoutId, ct);
            if (workout is null || (!workout.Ownership.IsOwnedBy(user) && !workout.Visibility.IsVisibleToUser(user.Id)))
            {
                logger.LogWarning(context, $"Workout '{workoutId}' is unavailable to the current user.");
                return;
            }

            var equipment = await equipmentRepository.ListAsync(ct);
            var equipmentNames = equipment.ToDictionary(item => item.Id, item => item.Name);
            var formattedWorkout = formattingService.FormatWorkout(
                workout,
                equipmentNames: equipmentNames,
                formattingOptions: new WorkoutFormattingOptions());

            WorkoutProvenanceLogger.Log(logger, workout.Provenance);
            logger.Log(context, $"{Environment.NewLine}{formattedWorkout}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogError(context, $"Could not display Workout '{workoutId}'. {exception.GetBaseException().Message}");
        }
    }
}
