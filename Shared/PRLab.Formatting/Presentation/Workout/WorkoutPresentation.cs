using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Formatting.Presentation.Workout;

public sealed record WorkoutPresentation(WorkoutId Id, string Name, string? Description, EstimatedDuration? EstimatedDuration,
    IReadOnlyList<WorkoutBlockAssignmentPresentation> Blocks, IReadOnlyList<string>? Diagnostics = null);

public sealed record WorkoutBlockAssignmentPresentation(int Sequence, WorkoutBlockId Id, WorkoutBlockPresentation? WorkoutBlock);

public sealed record WorkoutBlockPresentation(string Name, WorkoutBlockType BlockType, BlockRepeatPrescription? BlockRepeatPrescription,
    IReadOnlyList<WorkoutSegmentPresentation> Segments);

public sealed record WorkoutSegmentPresentation(WorkoutBlockSegmentId Id, string Name, int Sequence, WorkMode WorkMode,
    WorkIntentPrescription? Intent, WorkoutScoreType ScoreType, TimeConstraint? TimeConstraint, IntervalPrescription? IntervalPrescription,
    EstimatedDuration? EstimatedSegmentDuration, RestTarget? RestAfterStep, RestTarget? RestAfterSegment,
    IReadOnlyList<WorkoutStepPresentation> Steps);

public sealed record WorkoutStepPresentation(WorkoutBlockSegmentStepId Id, ExerciseId? ExerciseId, int Sequence,
    WorkoutStepKind StepKind, RestTarget? Rest, string? Notes, WorkoutStepPrescription? Prescription,
    ExercisePresentation? Exercise, IReadOnlyList<EffectiveMeasurementTarget> Measurements,
    IReadOnlyDictionary<int, IReadOnlyList<EffectiveMeasurementTarget>> RepeatMeasurements,
    IReadOnlyDictionary<LoadReference, string> LoadReferenceNames, IReadOnlyList<string>? Diagnostics = null,
    bool MeasurementResolutionFailed = false);

public sealed record ExercisePresentation(ExerciseId Id, string Name, string? Description,
    IReadOnlyList<ExerciseMovementPresentation> Steps, IReadOnlyDictionary<EquipmentId, string> EquipmentNames,
    EffectiveEquipmentConfiguration? Equipment,
    IReadOnlyDictionary<ExerciseStepsId, IReadOnlyList<AssistanceConfiguration>>? Assistance,
    IReadOnlyDictionary<ExerciseStepsId, RepExecutionDetails>? Execution);

public sealed record ExerciseMovementPresentation(ExerciseStepsId Id, MovementId MovementId, int Sequence,
    MovementPresentation? Movement, WorkTarget Target, LoadTarget LoadTarget, RestTarget RestBetweenReps,
    RestTarget TransitionAfterStep, LateralityExecution? EffectiveSideExecution, bool SideExecutionResolutionFailed,
    LateralityExecution? SideExecution, bool SideExecutionSpecified,
    IReadOnlyList<MeasurementTarget> MeasurementTargets, bool MeasurementTargetsSpecified,
    IReadOnlyCollection<EquipmentConfiguration> EquipmentConfigurations, bool EquipmentConfigurationsSpecified,
    IReadOnlyList<AssistanceConfiguration> AssistanceConfigurations, bool AssistanceConfigurationsSpecified,
    RepExecutionDetails ExecutionDetails);

public sealed record MovementPresentation(string Name, MovementTechnique? Technique,
    IReadOnlyDictionary<MovementExecutionPositionId, string> PositionNames);
