namespace PRLab.Application.WorkoutImport.Model.Validation;

public sealed record WorkoutImportValidationLocation
{
    public DateOnly? WorkoutDate { get; init; }

    public int? Order { get; init; }

    public string? SourceReference { get; init; }

    public string? ExerciseName { get; init; }

    public string? SourceText { get; init; }
}
