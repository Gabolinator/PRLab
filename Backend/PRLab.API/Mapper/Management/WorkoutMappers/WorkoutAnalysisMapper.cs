using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.Application.Features.Workout;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Model.Value.Prescription.Workout;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class WorkoutAnalysisMapper
{
    public static WorkoutAnalysisResultDTO ToResult(WorkoutAnalysisResult result) =>
        new(new WorkoutAnalysisReviewDTO(result.Review.SessionId, result.Review.Revision, result.Review.Workouts.Select(ToItem).ToArray()),
            result.HistoricalDiagnostics);

    public static WorkoutAnalysisReview ToReview(WorkoutAnalysisReviewDTO review) =>
        new(review.SessionId, review.Revision, review.Workouts.Select(ToItem).ToArray());

    private static WorkoutReviewItemDTO ToItem(WorkoutReviewItem item) => new(item.Id, item.Name, item.Description,
        item.EstimatedDuration, item.Blocks.Select(ToAssignment).ToArray(), ToProvenance(item.Provenance),
        item.Origin, item.OwnerUserId, item.Visibility, item.UpdateTargetId, item.PendingCorrections, item.ElementIdentities);

    private static WorkoutReviewItem ToItem(WorkoutReviewItemDTO item)
    {
        var provenance = ImportProvenance.New(item.Provenance.SourceType, item.Provenance.ImportedAt, item.Provenance.SourceName,
            item.Provenance.SourceIdentifier, item.Provenance.ImportProfile)
            .WithSourceItem(item.Provenance.SourceItemIdentifier, item.Provenance.ContentFingerprint, item.Provenance.SourceItemDate)
            .WithProfileFingerprint(item.Provenance.ImportProfileFingerprint);
        try
        {
            if (item.Blocks.Any(block => block is null)) throw new ArgumentException("Workout blocks cannot contain null entries.");
            return new WorkoutReviewItem(item.Id, item.Name, item.Description, item.EstimatedDuration,
                item.Blocks.Select(WorkoutCommandMapper.ToAssignment).ToArray(), provenance,
                item.Origin, item.OwnerUserId, item.Visibility, item.UpdateTargetId, item.PendingCorrections,
                item.ElementIdentities, item.MappingError, item.RawFingerprint);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return new WorkoutReviewItem(item.Id, item.Name, item.Description, item.EstimatedDuration, [], provenance,
                item.Origin, item.OwnerUserId, item.Visibility, item.UpdateTargetId, item.PendingCorrections,
                item.ElementIdentities, exception.Message,
                PRLab.Common.Utilities.ContentFingerprintCalculator.Calculate(System.Text.Json.JsonSerializer.Serialize(item)));
        }
    }

    private static partial WorkoutImportProvenanceGetDTO ToProvenance(ImportProvenance provenance);

    private static WorkoutBlockAssignmentPutDTO ToAssignment(WorkoutBlockAssignmentInput input) => new()
    {
        Id = input.Id?.Value, WorkoutBlockId = input.WorkoutBlockId?.Value, Sequence = input.Sequence ?? 1,
        Block = input.Block is { } block ? new WorkoutBlockPutDTO
        {
            Name = block.Name, BlockType = block.BlockType, RepeatPrescription = block.RepeatPrescription,
            Visibility = block.Visibility, Segments = block.Segments?.Select(ToSegment).ToArray()
        } : null
    };

    private static WorkoutBlockSegmentPutDTO ToSegment(WorkoutSegmentInput segment) => new()
    {
        Id = segment.Id?.Value, Name = segment.Name, Sequence = segment.Sequence, WorkMode = segment.WorkMode,
        Intent = segment.Intent, ScoreType = segment.ScoreType, TimeConstraint = segment.TimeConstraint,
        IntervalPrescription = segment.IntervalPrescription, EstimatedSegmentDuration = segment.EstimatedSegmentDuration,
        RestAfterSegment = segment.RestAfterSegment, RestAfterStep = segment.RestAfterStep, Steps = segment.Steps?.Select(ToStep).ToArray()
    };

    private static WorkoutBlockSegmentStepPutDTO ToStep(WorkoutStepInput step) => new()
    {
        Id = step.Id?.Value, Sequence = step.Sequence, StepKind = step.StepKind, ExerciseId = step.ExerciseId?.Value,
        Prescription = step.Prescription is { } prescription ? ToPrescription(prescription) : null,
        Rest = step.Rest, Notes = step.Notes
    };

    private static partial WorkoutStepPrescriptionPutDTO ToPrescription(WorkoutStepPrescription prescription);
}



