using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

public sealed record WorkoutBlockSegmentImportJsonDto
{
    public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Sequence { get; init; }

    public WorkMode WorkMode { get; init; }

    public WorkIntentPrescriptionImportJsonDto Intent { get; init; } = new();

    public WorkoutScoreType ScoreType { get; init; }

    public TimeConstraintImportJsonDto? TimeConstraint { get; init; }

    public IntervalPrescriptionImportJsonDto? IntervalPrescription { get; init; }

    public EstimatedDurationImportJsonDto? EstimatedSegmentDuration { get; init; }

    public RestTargetImportJsonDto? RestAfterStep { get; init; }

    public RestTargetImportJsonDto? RestAfterSegment { get; init; }

    public IReadOnlyList<WorkoutBlockSegmentStepImportJsonDto> Steps { get; init; } = [];

    public static WorkoutBlockSegmentImportJsonDto FromSegment(
        WorkoutBlockSegment segment, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(segment);

        return new WorkoutBlockSegmentImportJsonDto
        {
            Id = segment.Id.Value,
            Name = segment.Name,
            Sequence = segment.Sequence,
            WorkMode = segment.WorkMode,
            Intent = WorkIntentPrescriptionImportJsonDto.FromWorkIntentPrescription(
                segment.Intent),
            ScoreType = segment.ScoreType,
            TimeConstraint = TimeConstraintImportJsonDto.FromTimeConstraint(
                segment.TimeConstraint),
            IntervalPrescription = IntervalPrescriptionImportJsonDto.FromIntervalPrescription(
                segment.IntervalPrescription),
            EstimatedSegmentDuration = EstimatedDurationImportJsonDto.FromEstimatedDuration(
                segment.EstimatedSegmentDuration),
            RestAfterStep = RestTargetImportJsonDto.FromRestTarget(segment.RestAfterStep),
            RestAfterSegment = RestTargetImportJsonDto.FromRestTarget(segment.RestAfterSegment),
            Steps = segment.Steps
                .OrderBy(step => step.Sequence)
                .Select(step => WorkoutBlockSegmentStepImportJsonDto.FromStep(step, equipment))
                .ToList()
        };
    }
}