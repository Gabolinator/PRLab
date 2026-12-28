using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Workout;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class WorkoutMapper
{
    public static WorkoutGetDTO WithVisibility(WorkoutGetDTO workout, VisibilityScope visibility)
    {
        var copy = new WorkoutGetDTO();
        CopyFields(workout, copy);
        copy.Visibility = visibility;
        return copy;
    }

    public static WorkoutFormModel FromWorkout(WorkoutGetDTO workout) => new WorkoutFormModel
    {
        Name = workout.Name,
        Description = DescriptionMapper.DescriptionContent(workout.Description),
        Visibility = workout.Visibility,
        EstimatedDuration = workout.EstimatedDuration,
        Blocks = (workout.Blocks ?? []).OrderBy(assignment => assignment.Sequence).Select(FromAssignment).ToList()
    }.Copy();

    public static WorkoutPostDTO ToCreateDto(WorkoutFormModel form)
    {
        var snapshot = form.Copy();
        SetSequences(snapshot);
        return new WorkoutPostDTO
        {
            Name = StringNormalization.NormalizeName(snapshot.Name),
            Description = DescriptionMapper.CreateDescription(snapshot.Description),
            Visibility = snapshot.Visibility,
            EstimatedDuration = snapshot.EstimatedDuration,
            Blocks = snapshot.Blocks.Select(ToCreateAssignment).ToList()
        };
    }

    public static WorkoutPutDTO ToUpdateDto(WorkoutFormModel form)
    {
        var snapshot = form.Copy();
        SetSequences(snapshot);
        var request = new WorkoutPutDTO
        {
            Name = StringNormalization.NormalizeName(snapshot.Name),
            Description = DescriptionMapper.UpdateDescription(snapshot.Description),
            EstimatedDuration = snapshot.EstimatedDuration,
            Blocks = snapshot.Blocks
        };
        if (request.Description is null) request.ClearDescription();
        if (request.EstimatedDuration is null) request.ClearEstimatedDuration();
        return request;
    }

    public static WorkoutDraftDTO ToFormattingDraft(WorkoutFormModel form)
    {
        var snapshot = form.Copy();
        SetSequences(snapshot, normalizeNames: false);
        return new WorkoutDraftDTO
        {
            Name = snapshot.Name, Description = snapshot.Description, EstimatedDuration = snapshot.EstimatedDuration,
            Blocks = snapshot.Blocks
        };
    }

    private static partial void CopyFields(WorkoutGetDTO source, WorkoutGetDTO target);
    private static partial WorkoutStepPrescriptionPutDTO FromPrescription(WorkoutStepPrescription prescription);
    private static partial WorkoutStepPrescription ToCreatePrescription(WorkoutStepPrescriptionPutDTO prescription);

    private static WorkoutBlockAssignmentPutDTO FromAssignment(WorkoutBlockAssignmentGetDTO assignment) => new()
    {
        Id = assignment.Id,
        WorkoutBlockId = assignment.Block.Id,
        Sequence = assignment.Sequence,
        Block = new WorkoutBlockPutDTO
        {
            Name = assignment.Block.Name, BlockType = assignment.Block.BlockType,
            RepeatPrescription = assignment.Block.RepeatPrescription, Visibility = assignment.Block.Visibility,
            Segments = (assignment.Block.Segments ?? []).OrderBy(segment => segment.Sequence).Select(FromSegment).ToList()
        }
    };

    private static WorkoutBlockSegmentPutDTO FromSegment(WorkoutBlockSegmentGetDTO segment) => new()
    {
        Id = segment.Id, Name = segment.Name, Sequence = segment.Sequence,
        WorkMode = segment.WorkMode, Intent = segment.Intent, ScoreType = segment.ScoreType,
        TimeConstraint = segment.TimeConstraint, IntervalPrescription = segment.IntervalPrescription,
        EstimatedSegmentDuration = segment.EstimatedSegmentDuration, RestAfterStep = segment.RestAfterStep,
        RestAfterSegment = segment.RestAfterSegment,
        Steps = (segment.Steps ?? []).OrderBy(step => step.Sequence).Select(step => new WorkoutBlockSegmentStepPutDTO
        {
            Id = step.Id, StepKind = step.StepKind, Sequence = step.Sequence,
            ExerciseId = step.Exercise?.Id, Notes = step.Notes, Rest = step.Rest,
            Prescription = step.Prescription is { } prescription ? FromPrescription(prescription) : null
        }).ToList()
    };

    private static WorkoutBlockAssignmentPostDTO ToCreateAssignment(WorkoutBlockAssignmentPutDTO assignment) => new()
    {
        Sequence = assignment.Sequence,
        WorkoutBlockId = assignment.Block is null ? assignment.WorkoutBlockId : null,
        Block = assignment.Block is { } block ? new WorkoutBlockPostDTO
        {
            Name = block.Name, BlockType = block.BlockType, Visibility = block.Visibility,
            RepeatPrescription = block.RepeatPrescription,
            Segments = (block.Segments ?? []).Select(ToCreateSegment).ToList()
        } : null
    };

    private static WorkoutBlockSegmentPostDTO ToCreateSegment(WorkoutBlockSegmentPutDTO segment) => new()
    {
        Name = segment.Name, Sequence = segment.Sequence, WorkMode = segment.WorkMode,
        Intent = segment.Intent, ScoreType = segment.ScoreType, TimeConstraint = segment.TimeConstraint,
        IntervalPrescription = segment.IntervalPrescription, EstimatedSegmentDuration = segment.EstimatedSegmentDuration,
        RestAfterStep = segment.RestAfterStep, RestAfterSegment = segment.RestAfterSegment,
        Steps = (segment.Steps ?? []).Select(step => new WorkoutBlockSegmentStepPostDTO
        {
            StepKind = step.StepKind, Sequence = step.Sequence, ExerciseId = step.ExerciseId,
            Rest = step.Rest, Notes = step.Notes,
            Prescription = step.Prescription is { } prescription ? ToCreatePrescription(prescription) : null
        }).ToList()
    };

    private static void SetSequences(WorkoutFormModel form, bool normalizeNames = true)
    {
        var sequence = 0;
        foreach (var assignment in form.Blocks)
        {
            assignment.Sequence = ++sequence;
            if (assignment.Block is not { } block) continue;
            if (normalizeNames) block.Name = StringNormalization.NormalizeName(block.Name);
            var segmentSequence = 0;
            foreach (var segment in block.Segments ?? [])
            {
                if (normalizeNames) segment.Name = segment.Name.Trim();
                segment.Sequence = ++segmentSequence;
                var stepSequence = 0;
                foreach (var step in segment.Steps ?? [])
                {
                    step.Sequence = ++stepSequence;
                    if (step.Prescription?.Partition is not { } partition) continue;
                    var repeatSequence = 0;
                    foreach (var repeat in partition.RepeatDetails ?? []) repeat.Sequence = ++repeatSequence;
                    if (partition.Strategy == WorkPartitionStrategy.VariableRepeats) partition.RepeatCount = repeatSequence;
                }
            }
        }
    }
}
