using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Model;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.Models.ImportDraft;

public sealed record WorkoutImportRowDraft
{
    public required string SourceText { get; init; }

    public required string SourceReference { get; init; }

    public string? OriginalSourceText { get; init; }

    public int? Order { get; init; }

    public string? Details { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<WorkoutImportExercisePart> ExerciseParts { get; init; } = [];

    public IReadOnlyList<WorkoutImportExerciseInterpretation> ExerciseInterpretations { get; init; } = [];

    public IReadOnlyList<WorkoutImportSemanticItem> RowSemanticItems { get; init; } = [];

    public IReadOnlyList<WorkoutImportPrescriptionDraft> Prescriptions { get; init; } = [];

    public IReadOnlyList<WorkoutWorkWindowDraft> WorkWindows { get; init; } = [];

    public IReadOnlyList<WorkoutImportTextFragment> UnconsumedText { get; init; } = [];

    public IReadOnlyList<WorkoutImportWarning> Warnings { get; init; } = [];
}

public sealed record WorkoutImportPrescriptionDraft(
    string? SourceReference, WorkoutStepImportDraft Step, int? TimeCapSeconds = null)
{
    public ExerciseId? ExerciseId { get; init; }

    public string? ExerciseSourceReference { get; init; }

    public int? ExerciseSourceOffset { get; init; }
}

public sealed record WorkoutWorkWindowDraft(
    WorkMode Mode, int DurationSeconds, string SourceText, string? SourceReference);

public sealed record WorkoutImportTextFragment(string? SourceReference, string Text)
{
    public int? SourceOffset { get; init; }
}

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
