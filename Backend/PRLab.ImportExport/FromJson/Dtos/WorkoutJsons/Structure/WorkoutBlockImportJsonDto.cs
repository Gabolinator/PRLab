using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

public sealed record WorkoutBlockImportJsonDto
{
    public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string NameKey { get; init; } = string.Empty;

    public WorkoutBlockType BlockType { get; init; }

    public BlockRepeatPrescriptionImportJsonDto BlockRepeatPrescription { get; init; } = new();

    public IReadOnlyList<WorkoutBlockSegmentImportJsonDto> Segments { get; init; } = [];

    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;

    public Guid? OwnerUserId { get; init; }
    
    public VisibilityScope? VisibilityScope { get; init; }

    public static WorkoutBlockImportJsonDto FromWorkoutBlock(WorkoutBlock workoutBlock, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(workoutBlock);

        return new WorkoutBlockImportJsonDto
        {
            Id = workoutBlock.Id.Value,
            Name = workoutBlock.Name,
            NameKey = workoutBlock.NameKey,
            BlockType = workoutBlock.BlockType,
            BlockRepeatPrescription =
                BlockRepeatPrescriptionImportJsonDto.FromBlockRepeatPrescription(
                    workoutBlock.BlockRepeatPrescription),
            Segments = workoutBlock.Segments
                .OrderBy(segment => segment.Sequence)
                .Select(segment => WorkoutBlockSegmentImportJsonDto.FromSegment(segment, equipment))
                .ToList(),
            Origin = workoutBlock.Ownership.Origin,
            OwnerUserId = workoutBlock.Ownership.OwnerUserId?.Value,
            VisibilityScope = workoutBlock.Visibility.Scope,
        };
    }
}