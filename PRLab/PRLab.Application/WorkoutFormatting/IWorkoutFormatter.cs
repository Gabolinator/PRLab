using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutFormatting;

public interface IWorkoutFormatter
{
    WorkoutFormat Format { get; }

    string FormatWorkout(
        Workout workout,
        IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null,
        WorkoutFormattingOptions? formattingOptions = null);
}
