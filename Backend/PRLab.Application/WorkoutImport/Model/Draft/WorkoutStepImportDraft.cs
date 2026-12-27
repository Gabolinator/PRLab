using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;

using PRLab.Application.WorkoutImport.Model.Semantic;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutStepImportDraft
{
    public required string SourceText { get; init; }

    public string? ExerciseName { get; init; }

    public ExerciseId? ExerciseId { get; init; }

    public WorkoutStepKind StepKind { get; init; }

    public string? SourceReference { get; init; }
    public int? SourceOffset { get; init; }
    public WorkoutWorkPartitionImportDraft? Partition { get; init; }
    public WorkoutWorkImportDraft? Work { get; init; }

    public WorkoutLoadImportDraft? Load { get; init; }

    public WorkoutRestImportDraft? Rest { get; init; }

    public WorkoutCadenceImportDraft? Cadence { get; init; }

    public IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementTarget> MeasurementTargets { get; init; } = [];

    public WorkoutExecutionImportDraft? Execution { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<WorkoutEquipmentConfigurationDraft> EquipmentConfigurations { get; init; } = [];
    public IReadOnlyList<WorkoutTechniqueSemantic> TechniqueRequirements { get; init; } = [];
    public IReadOnlyList<WorkoutAssistanceSemantic> AssistanceRequirements { get; init; } = [];
    public IReadOnlyList<WorkoutImportAttributeAssignment> Attributes { get; init; } = [];

    public decimal Confidence { get; init; }
    
    public int? Order { get; init; }
}
