using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutFormatting;

public interface IWorkoutFormattingService
{
    string FormatWorkout(
        Workout workout,
        WorkoutFormat format = WorkoutFormat.PlainText,
        IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null,
        WorkoutFormattingOptions? formattingOptions = null);
}
