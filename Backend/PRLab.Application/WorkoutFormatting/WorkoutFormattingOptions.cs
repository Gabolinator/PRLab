namespace PRLab.Application.WorkoutFormatting;

public sealed record WorkoutFormattingOptions
{
    public bool IncludeWorkoutDescription { get; init; } = true;

    public bool IncludeExerciseDescriptions { get; init; }

    public bool IncludeEquipment { get; init; } = true;

    public bool IncludeScoringInstructions { get; init; } = true;
}