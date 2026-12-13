using System.Text.Json.Serialization;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Structure;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons;

public sealed record WorkoutSeedJsonDto
{
    public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string NameKey { get; init; } = string.Empty;

    public DescriptionSeedJsonDto? Description { get; init; }

    public EstimatedDurationSeedJsonDto? EstimatedDuration { get; init; }

    public IReadOnlyList<WorkoutBlockAssignmentSeedJsonDto> Blocks { get; init; } = [];

    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;

    public Guid? OwnerUserId { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorkoutImportProvenanceSeedJsonDto? Provenance { get; init; }
    
    public VisibilityScope? VisibilityScope { get; init; }

    public SeedAction Action { get; init; } = SeedAction.Ignore;

    public static WorkoutSeedJsonDto FromWorkout(Workout workout, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(workout);

        return new WorkoutSeedJsonDto
        {
            Id = workout.Id.Value,
            Name = workout.Name,
            NameKey = workout.NameKey,
            Description = workout.Description is null
                ? null
                : DescriptionSeedJsonDto.FromDescription(workout.Description),
            EstimatedDuration = EstimatedDurationSeedJsonDto.FromEstimatedDuration(
                workout.EstimatedDuration),
            Blocks = workout.Blocks
                .OrderBy(assignment => assignment.Sequence)
                .Select(assignment => WorkoutBlockAssignmentSeedJsonDto.FromAssignment(assignment, equipment))
                .ToList(),
            Origin = workout.Ownership.Origin,
            OwnerUserId = workout.Ownership.OwnerUserId?.Value,
            Provenance = workout.Provenance is { } provenance
                ? new WorkoutImportProvenanceSeedJsonDto(
                    provenance.SourceType,
                    provenance.SourceName,
                    provenance.SourceIdentifier,
                    provenance.SourceItemIdentifier,
                    provenance.SourceItemDate,
                    provenance.ImportProfile,
                    provenance.ContentFingerprint,
                    provenance.ImportedAt)
                : null,
            Action = SeedAction.Ignore,
            VisibilityScope = workout.Visibility.Scope
        };
    }
}
public sealed record WorkoutImportProvenanceSeedJsonDto(
    ImportSourceType SourceType,
    string? SourceName,
    string? SourceIdentifier,
    string? SourceItemIdentifier,
    DateOnly? SourceItemDate,
    string? ImportProfile,
    string? ContentFingerprint,
    DateTimeOffset ImportedAt);
