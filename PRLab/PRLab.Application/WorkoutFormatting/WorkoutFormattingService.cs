using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutFormatting;

public sealed class WorkoutFormattingService(IEnumerable<IWorkoutFormatter> formatters) : IWorkoutFormattingService
{
    private readonly IReadOnlyDictionary<WorkoutFormat, IWorkoutFormatter> formattersByFormat =
        formatters.ToDictionary(formatter => formatter.Format);

    public string FormatWorkout(
        Workout workout,
        WorkoutFormat format = WorkoutFormat.PlainText,
        IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null,
        WorkoutFormattingOptions? formattingOptions = null)
    {
        var options = formattingOptions ?? new WorkoutFormattingOptions();
        
        ArgumentNullException.ThrowIfNull(workout);

        if (!formattersByFormat.TryGetValue(format, out var formatter))
        {
            throw new NotSupportedException($"No workout formatter is registered for '{format}'.");
        }

        return formatter.FormatWorkout(workout, equipmentNames, options);
    }
}
