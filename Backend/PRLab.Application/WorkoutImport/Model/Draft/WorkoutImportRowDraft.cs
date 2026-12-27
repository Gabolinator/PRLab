using PRLab.Application.WorkoutImport.Model.Semantic;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutImportRowDraft
{
    public required string SourceText { get; init; }

    public required string SourceReference { get; init; }

    public string? OriginalSourceText { get; init; }

    public int? Order { get; init; }

    public string? StandaloneBlockHeading { get; init; }

    public string? Details { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<WorkoutImportExercisePart> ExerciseParts { get; init; } = [];

    public IReadOnlyList<WorkoutImportExerciseInterpretation> ExerciseInterpretations { get; init; } = [];

    public IReadOnlyList<WorkoutImportSemanticItem> RowSemanticItems { get; init; } = [];

    public IReadOnlyList<WorkoutImportPrescriptionDraft> Prescriptions { get; init; } = [];

    public IReadOnlyList<WorkoutStepImportDraft> Steps { get; init; } = [];
    public IReadOnlyList<WorkoutWorkWindowDraft> WorkWindows { get; init; } = [];

    public IReadOnlyList<WorkoutImportTextFragment> UnconsumedText { get; init; } = [];

    public IReadOnlyList<WorkoutImportWarning> Warnings { get; init; } = [];

    internal bool HasSourceReference => !string.IsNullOrWhiteSpace(SourceReference);

    public WorkoutImportRowDraft WithResolvedSteps() =>
        this with { Steps = Normalization.WorkoutImportStepResolver.Resolve(this) };

    internal bool MatchesSource(string? reference, int? order) =>
        HasSourceReference && SourceReference == reference && Order == order;
}
