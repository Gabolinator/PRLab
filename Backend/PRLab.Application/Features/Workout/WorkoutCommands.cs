using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using WorkoutEntity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed record CreateWorkoutCommand : IRequest<Result<WorkoutEntity>>
{
    public required string Name { get; init; }
    public string? DescriptionContent { get; init; }
    public LocalizationHelper.Language? DescriptionLanguage { get; init; }
    public EstimatedDuration? EstimatedDuration { get; init; }
    public VisibilityScope? Visibility { get; init; }
    public IReadOnlyList<WorkoutBlockAssignmentInput> Blocks { get; init; } = [];
}

public sealed record UpdateWorkoutCommand(WorkoutId Id, WorkoutUpdate Update,
    IReadOnlyList<WorkoutBlockAssignmentInput>? Blocks) : IRequest<Result<WorkoutEntity>>;

public sealed record DeleteWorkoutCommand(WorkoutId Id) : IRequest<Result<bool>>;

public sealed record AddWorkoutBlockCommand(WorkoutId Id, WorkoutBlockAssignmentInput Block) : IRequest<Result<WorkoutEntity>>;

public sealed record RemoveWorkoutBlockCommand(WorkoutId Id, WorkoutBlockAssignmentId AssignmentId) : IRequest<Result<WorkoutEntity>>;

public sealed record ReorderWorkoutBlocksCommand(WorkoutId Id, IReadOnlyList<WorkoutBlockOrder> Blocks) : IRequest<Result<WorkoutEntity>>;

public sealed record WorkoutBlockOrder(WorkoutBlockAssignmentId AssignmentId, int Sequence);

public sealed record WorkoutBlockAssignmentInput
{
    public WorkoutBlockAssignmentId? Id { get; init; }
    public WorkoutBlockId? WorkoutBlockId { get; init; }
    public WorkoutBlockInput? Block { get; init; }
    public int? Sequence { get; init; }
}

public sealed record WorkoutBlockInput
{
    public required string Name { get; init; }
    public required WorkoutBlockType BlockType { get; init; }
    public required BlockRepeatPrescription RepeatPrescription { get; init; }
    public VisibilityScope? Visibility { get; init; }
    public IReadOnlyList<WorkoutSegmentInput>? Segments { get; init; }
}

public sealed record WorkoutSegmentInput
{
    public WorkoutBlockSegmentId? Id { get; init; }
    public required string Name { get; init; }
    public required int Sequence { get; init; }
    public required WorkMode WorkMode { get; init; }
    public required WorkIntentPrescription Intent { get; init; }
    public required WorkoutScoreType ScoreType { get; init; }
    public TimeConstraint? TimeConstraint { get; init; }
    public IntervalPrescription? IntervalPrescription { get; init; }
    public EstimatedDuration? EstimatedSegmentDuration { get; init; }
    public RestTarget? RestAfterStep { get; init; }
    public RestTarget? RestAfterSegment { get; init; }
    public IReadOnlyList<WorkoutStepInput>? Steps { get; init; }
}

public sealed record WorkoutStepInput
{
    public WorkoutBlockSegmentStepId? Id { get; init; }
    public required WorkoutStepKind StepKind { get; init; }
    public required int Sequence { get; init; }
    public ExerciseId? ExerciseId { get; init; }
    public WorkoutStepPrescription? Prescription { get; init; }
    public bool PreserveEquipmentOverrides { get; init; }
    public bool PreserveExecutionOverrides { get; init; }
    public bool PreserveAssistanceOverrides { get; init; }
    public bool PreserveMeasurementOverrides { get; init; }
    public RestTarget? Rest { get; init; }
    public string? Notes { get; init; }
}

