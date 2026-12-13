using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutImportPrescriptionDraft(
    string? SourceReference,
    WorkoutStepImportDraft Step,
    int? TimeCapSeconds = null)
{
    public int? SourceColumnIndex { get; init; }
    public ExerciseId? ExerciseId { get; init; }

    public string? ExerciseSourceReference { get; init; }

    public int? ExerciseSourceOffset { get; init; }
}
