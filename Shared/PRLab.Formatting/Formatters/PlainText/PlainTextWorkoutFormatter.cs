using System.Text;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Formatters.Shared;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Models;
using PRLab.Formatting.Options;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Formatters.PlainText;

public sealed class PlainTextWorkoutFormatter : IFormatter<WorkoutPresentation>
{
    public DocumentFormatDefinition Format => DocumentFormatDefinition.PlainText;

    public FormattedDocument FormatDocument(IReadOnlyCollection<WorkoutPresentation> presentations, FormattingOptions? options = null)
    {
        var workoutOptions = WorkoutFormattingOptions.Validate(options);
        var renderer = new WorkoutTextRenderer();
        var content = string.Join(Environment.NewLine + Environment.NewLine + "----------------------------------------" + Environment.NewLine + Environment.NewLine,
            presentations.Select(workout => renderer.FormatWorkout(workout, formattingOptions: workoutOptions)));
        return new(Format, Encoding.UTF8.GetBytes(content));
    }

    public string FormatWorkout(Workout workout, IReadOnlyDictionary<EquipmentId, string>? equipmentNames = null, WorkoutFormattingOptions? formattingOptions = null) =>
        Encoding.UTF8.GetString(FormatDocument([new WorkoutPresentationBuilder().Build(new(workout, equipmentNames))], formattingOptions).Content.Span);
}
