using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Features.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using Riok.Mapperly.Abstractions;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
public static partial class WorkoutCommandMapper
{
    public static CreateWorkoutCommand ToCreateCommand(WorkoutPostDTO payload) => new()
    {
        Name = payload.Name, DescriptionContent = payload.Description?.Content, DescriptionLanguage = payload.Description?.Language,
        Visibility = payload.Visibility, EstimatedDuration = payload.EstimatedDuration,
        Blocks = MapRequired(payload.Blocks, ToAssignment, "blocks")
    };

    public static UpdateWorkoutCommand ToUpdateCommand(WorkoutId id, WorkoutPutDTO payload) =>
        new(id, WorkoutUpdateMapper.ToUpdate(payload), MapOptional(payload.Blocks, ToAssignment, "blocks"));

    public static WorkoutDraftFormattingInput ToDraft(WorkoutDraftDTO payload) => new(
        payload.Name ?? string.Empty, payload.Description, payload.EstimatedDuration, MapRequired(payload.Blocks, ToAssignment, "blocks"));

    public static IReadOnlyList<WorkoutBlockOrder> ToOrder(WorkoutBlockOrderPutDTO payload) =>
        MapRequired(payload.Blocks, item => new WorkoutBlockOrder(new WorkoutBlockAssignmentId(item.AssignmentId), item.Sequence), "blocks");

    public static WorkoutBlockAssignmentInput ToAssignment(WorkoutBlockAssignmentPostDTO payload) => new()
    {
        WorkoutBlockId = payload.WorkoutBlockId is { } id ? new WorkoutBlockId(id) : null,
        Block = payload.Block is null ? null : ToBlock(payload.Block), Sequence = payload.Sequence
    };

    public static WorkoutBlockAssignmentInput ToAssignment(WorkoutBlockAssignmentPutDTO payload) => new()
    {
        Id = payload.Id is { } assignmentId ? new WorkoutBlockAssignmentId(assignmentId) : null,
        WorkoutBlockId = payload.WorkoutBlockId is { } blockId ? new WorkoutBlockId(blockId) : null,
        Block = payload.Block is null ? null : ToBlock(payload.Block), Sequence = payload.Sequence
    };

    public static WorkoutBlockInput ToBlock(WorkoutBlockPostDTO payload) =>
        MapBlock(payload, MapRequired(payload.Segments, ToSegment, "segments"));

    public static WorkoutBlockInput ToBlock(WorkoutBlockPutDTO payload) =>
        MapBlock(payload, MapOptional(payload.Segments, ToSegment, "segments"));

    private static partial WorkoutBlockInput MapBlock(WorkoutBlockPostDTO payload, IReadOnlyList<WorkoutSegmentInput>? segments);

    private static partial WorkoutBlockInput MapBlock(WorkoutBlockPutDTO payload, IReadOnlyList<WorkoutSegmentInput>? segments);


    private static WorkoutSegmentInput ToSegment(WorkoutBlockSegmentPostDTO payload) =>
        MapSegment(payload, MapRequired(payload.Steps, ToStep, "steps"));

    private static WorkoutSegmentInput ToSegment(WorkoutBlockSegmentPutDTO payload) =>
        MapSegment(payload, MapOptional(payload.Steps, ToStep, "steps"),
            payload.Id is { } id ? new WorkoutBlockSegmentId(id) : null);

    [MapperIgnoreTarget(nameof(WorkoutSegmentInput.Id))]
    private static partial WorkoutSegmentInput MapSegment(WorkoutBlockSegmentPostDTO payload, IReadOnlyList<WorkoutStepInput>? steps);

    private static partial WorkoutSegmentInput MapSegment(WorkoutBlockSegmentPutDTO payload, IReadOnlyList<WorkoutStepInput>? steps,
        WorkoutBlockSegmentId? id);

    private static WorkoutStepInput ToStep(WorkoutBlockSegmentStepPostDTO payload) =>
        MapStep(payload, null, payload.ExerciseId is { } id ? new ExerciseId(id) : null);

    private static WorkoutStepInput ToStep(WorkoutBlockSegmentStepPutDTO payload)
    {
        var prescription = payload.Prescription;
        return new WorkoutStepInput
        {
            Id = payload.Id is { } stepId ? new WorkoutBlockSegmentStepId(stepId) : null,
            StepKind = payload.StepKind, Sequence = payload.Sequence,
            ExerciseId = payload.ExerciseId is { } exerciseId ? new ExerciseId(exerciseId) : null,
            Rest = payload.Rest, Notes = payload.Notes,
            Prescription = prescription is null ? null : WorkoutStepPrescription.New(
                prescription.WorkTarget, prescription.LoadTarget, prescription.RestAfterStep, prescription.TimeConstraint,
                prescription.EstimatedStepDuration, prescription.Partition, prescription.IntentOverride, prescription.SideExecution,
                prescription.Notes, prescription.EquipmentConfigurationOverrides, prescription.ExecutionOverrides, prescription.AssistanceOverrides,
                prescription.MeasurementOverrides),
            PreserveEquipmentOverrides = prescription is not null && prescription.EquipmentConfigurationOverrides is null,
            PreserveExecutionOverrides = prescription is not null && prescription.ExecutionOverrides is null,
            PreserveAssistanceOverrides = prescription is not null && prescription.AssistanceOverrides is null,
            PreserveMeasurementOverrides = prescription is not null && prescription.MeasurementOverrides is null
        };
    }

    [MapperIgnoreTarget(nameof(WorkoutStepInput.PreserveEquipmentOverrides))]
    [MapperIgnoreTarget(nameof(WorkoutStepInput.PreserveExecutionOverrides))]
    [MapperIgnoreTarget(nameof(WorkoutStepInput.PreserveAssistanceOverrides))]
    [MapperIgnoreTarget(nameof(WorkoutStepInput.PreserveMeasurementOverrides))]
    private static partial WorkoutStepInput MapStep(WorkoutBlockSegmentStepPostDTO payload, WorkoutBlockSegmentStepId? id, ExerciseId? exerciseId);

    private static IReadOnlyList<TResult> MapRequired<T, TResult>(IReadOnlyList<T>? items, Func<T, TResult> map, string field) where T : class
    {
        ArgumentNullException.ThrowIfNull(items, field);
        if (items.Any(item => item is null))
        {
            throw new ArgumentException($"Workout {field} cannot contain null elements.", field);
        }

        return items.Select(map).ToArray();
    }

    private static IReadOnlyList<TResult>? MapOptional<T, TResult>(IReadOnlyList<T>? items, Func<T, TResult> map, string field) where T : class =>
        items is null ? null : MapRequired(items, map, field);
}


