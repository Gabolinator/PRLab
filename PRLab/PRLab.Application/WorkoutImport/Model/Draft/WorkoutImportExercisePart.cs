using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutImportExercisePart
{
    public required string SourceText { get; init; }

    public string? SourceReference { get; init; }

    public int? SourceOffset { get; init; }

    public string? MatchedText { get; init; }

    public string? RemainingText { get; init; }

    public string? ExerciseName { get; init; }

    public ExerciseId? ExerciseId { get; init; }

    public IReadOnlyList<WorkoutImportAttributeAssignment> Attributes { get; init; } = [];

    public IReadOnlyList<WorkoutImportAttributeAssignment> ExpectedAttributes { get; init; } = [];

    public IReadOnlyList<WorkoutImportAttributeAssignment> PossiblyMissingAttributes { get; init; } = [];

    public string? Warning { get; init; }

    public bool HasAttribute(WorkoutImportAttributeAssignment attribute)
    {
       return Attributes.Any(a => a.Type == attribute.Type);
    }

    public WorkoutImportExercisePart WithPossiblyMissingAttributes(
        List<WorkoutImportAttributeAssignment> possiblyMissing)
        => this with
        {
            PossiblyMissingAttributes = possiblyMissing,
        };
}
