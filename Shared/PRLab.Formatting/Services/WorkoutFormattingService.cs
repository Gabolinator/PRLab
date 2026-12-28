using System.Text;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Models;
using PRLab.Formatting.Options;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Services;

public interface IWorkoutFormattingService
{
    string FormatWorkout(Workout workout, IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null, WorkoutFormattingOptions? formattingOptions = null);
}

public sealed class WorkoutFormattingService(IEnumerable<IFormatter<WorkoutPresentation>> formatters) : IWorkoutFormattingService
{
    private readonly FormattingService<WorkoutPresentation> service = new(formatters);

    public string FormatWorkout(Workout workout, IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null, WorkoutFormattingOptions? formattingOptions = null) =>
        Encoding.UTF8.GetString(service.FormatDocument([new WorkoutPresentationBuilder().Build(new(workout, equipmentNames))],
            DocumentFormat.PlainText, formattingOptions).Content.Span);
}
