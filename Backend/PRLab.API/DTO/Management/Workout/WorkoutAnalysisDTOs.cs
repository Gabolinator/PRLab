using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Text.Json.Serialization;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Application.Features.Workout;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Management.Workout;

[JsonConverter(typeof(WorkoutReviewItemJsonConverter))]
public sealed record WorkoutReviewItemDTO(Guid Id, string Name, string? Description, EstimatedDuration? EstimatedDuration,
    [property: ValidateNever] IReadOnlyList<WorkoutBlockAssignmentPutDTO> Blocks, WorkoutImportProvenanceGetDTO Provenance,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope Visibility, Guid? UpdateTargetId, IReadOnlyList<WorkoutReviewDiagnostic>? PendingCorrections = null,
    IReadOnlyList<WorkoutReviewElementIdentity>? ElementIdentities = null)
{
    [JsonIgnore] public string? MappingError { get; init; }
    [JsonIgnore] public string? RawFingerprint { get; init; }
}

public sealed record WorkoutAnalysisReviewDTO(Guid SessionId, long Revision, [property: ValidateNever] IReadOnlyList<WorkoutReviewItemDTO> Workouts);
public sealed record WorkoutAnalysisResultDTO(WorkoutAnalysisReviewDTO Review, IReadOnlyList<WorkoutReviewDiagnostic> HistoricalDiagnostics);
public sealed record WorkoutReviewGenerationDTO(WorkoutReviewValidation Validation, string? Json, WorkoutImportPreviewResultDTO? Preview);
public sealed record GenerateWorkoutReviewDTO(WorkoutAnalysisReviewDTO Review, string Digest, IReadOnlyCollection<Guid> SelectedIds, bool Preview);
public sealed record FormatWorkoutReviewDTO([property: ValidateNever] WorkoutReviewItemDTO Workout, string Format);


