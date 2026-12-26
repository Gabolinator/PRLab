using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

public sealed record WorkoutBlockSegmentStepImportJsonDto
{
    public Guid? Id { get; init; }

    public int Sequence { get; init; }

    public WorkoutStepKind StepKind { get; init; }

    public EntityReferenceJsonDto? Exercise { get; init; }

    public WorkoutStepPrescriptionImportJsonDto? Prescription { get; init; }

    public RestTargetImportJsonDto? Rest { get; init; }

    public string? Notes { get; init; }

    public static WorkoutBlockSegmentStepImportJsonDto FromStep(
        WorkoutBlockSegmentStep step, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(step);

        return new WorkoutBlockSegmentStepImportJsonDto
        {
            Id = step.Id.Value,
            Sequence = step.Sequence,
            StepKind = step.StepKind,
            Exercise = step.Exercise is null
                ? null
                : new EntityReferenceJsonDto
                {
                    Id = step.Exercise.Id.Value,
                    Name = step.Exercise.Name,
                    NameKey = step.Exercise.NameKey
                },
            Prescription = WorkoutStepPrescriptionImportJsonDto.FromPrescription(
                step.Prescription,
                step.Exercise,
                equipment),
            Rest = RestTargetImportJsonDto.FromRestTarget(step.Rest),
            Notes = step.Notes
        };
    }
}