namespace PRLab.Formatting.Options;

public record FormattingOptions;

public sealed record WorkoutFormattingOptions : FormattingOptions
{
    public bool IncludeWorkoutDescription { get; init; } = true;
    public bool IncludeExerciseDescriptions { get; init; }
    public bool IncludeEquipment { get; init; } = true;
    public bool IncludeScoringInstructions { get; init; } = true;

    internal static WorkoutFormattingOptions Validate(FormattingOptions? options) => options switch
    {
        null => new(),
        WorkoutFormattingOptions workoutOptions => workoutOptions,
        _ => throw new ArgumentException("Workout formatting requires workout formatting options.", nameof(options))
    };
}
