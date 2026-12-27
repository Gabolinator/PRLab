using PRLab.Application.Models.Import;
using System.Text.Json.Serialization;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

public sealed record WorkoutImportJsonDto : EntityImportData
{

    public bool? CheckForEquivalentContent { get; init; }

    public DescriptionImportJsonDto? Description { get; init; }

    public EstimatedDurationImportJsonDto? EstimatedDuration { get; init; }

    public IReadOnlyList<WorkoutBlockAssignmentImportJsonDto> Blocks { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ImportProvenanceJsonDto? Provenance { get; init; }

    public static WorkoutImportJsonDto FromWorkout(Workout workout, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(workout);

        return new WorkoutImportJsonDto
        {
            Id = workout.Id.Value,
            Name = workout.Name,
            NameKey = workout.NameKey,
            Description = workout.Description is null
                ? null
                : DescriptionImportJsonDto.FromDescription(workout.Description),
            EstimatedDuration = EstimatedDurationImportJsonDto.FromEstimatedDuration(
                workout.EstimatedDuration),
            Blocks = workout.Blocks
                .OrderBy(assignment => assignment.Sequence)
                .Select(assignment => WorkoutBlockAssignmentImportJsonDto.FromAssignment(assignment, equipment))
                .ToList(),
            Origin = workout.Ownership.Origin,
            OwnerUserId = workout.Ownership.OwnerUserId?.Value,
            Provenance = workout.Provenance is { } provenance
                ? new ImportProvenanceJsonDto(
                    provenance.SourceType,
                    provenance.SourceName,
                    provenance.SourceIdentifier,
                    provenance.SourceItemIdentifier,
                    provenance.SourceItemDate,
                    provenance.ImportProfile,
                    provenance.ContentFingerprint,
                    provenance.ImportedAt, provenance.ImportProfileFingerprint)
                : null,
            Action = ImportOperation.Ignore,
            VisibilityScope = workout.Visibility.Scope
        };
    }
}
public sealed record ImportProvenanceJsonDto(
    ImportSourceType SourceType,
    string? SourceName,
    string? SourceIdentifier,
    string? SourceItemIdentifier,
    DateOnly? SourceDate,
    string? ImportProfile,
    string? SourceFingerprint,
    DateTimeOffset ImportedAt,
    string? ImportProfileFingerprint = null);
