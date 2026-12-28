using System.Text;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Formatters.Shared;
using PRLab.Formatting.Models;
using PRLab.Formatting.Options;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Formatters.Markdown;

public sealed class MarkdownWorkoutFormatter : IFormatter<WorkoutPresentation>
{
    public DocumentFormatDefinition Format => DocumentFormatDefinition.Markdown;

    public FormattedDocument FormatDocument(IReadOnlyCollection<WorkoutPresentation> presentations, FormattingOptions? options = null)
    {
        var workoutOptions = WorkoutFormattingOptions.Validate(options);
        var renderer = new WorkoutTextRenderer();
        var content = string.Join("\n\n---\n\n", presentations.Select(workout =>
            renderer.FormatWorkout(workout, markdown: true, formattingOptions: workoutOptions).ReplaceLineEndings("\n")));
        return new(Format, Encoding.UTF8.GetBytes(content));
    }
}
