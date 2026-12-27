using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Application.Features.Workout;
using PRLab.Common.Utilities;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Management.Workout;

// Each review item is independent. Invalid nested values must not invalidate the entire review request.
public sealed class WorkoutReviewItemJsonConverter : JsonConverter<WorkoutReviewItemDTO>
{
    private sealed record WireItem(Guid Id, string Name, string? Description, EstimatedDuration? EstimatedDuration,
        IReadOnlyList<WorkoutBlockAssignmentPutDTO> Blocks, WorkoutImportProvenanceGetDTO Provenance,
        DataOrigin Origin, Guid? OwnerUserId, VisibilityScope Visibility, Guid? UpdateTargetId,
        IReadOnlyList<WorkoutReviewDiagnostic>? PendingCorrections, IReadOnlyList<WorkoutReviewElementIdentity>? ElementIdentities);

    public override WorkoutReviewItemDTO Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        var rawFingerprint = ContentFingerprintCalculator.Calculate(root.GetRawText());
        try
        {
            var item = root.Deserialize<WireItem>(options) ?? throw new JsonException("Workout is empty.");
            if (item.Provenance is null || item.Blocks is null)
                throw new JsonException("Workout provenance and blocks are required.");
            return new WorkoutReviewItemDTO(item.Id, item.Name, item.Description, item.EstimatedDuration, item.Blocks,
                item.Provenance, item.Origin, item.OwnerUserId, item.Visibility, item.UpdateTargetId,
                item.PendingCorrections, item.ElementIdentities);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            var id = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out var parsed)
                ? parsed : Guid.Empty;
            var name = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("name", out var nameValue) && nameValue.ValueKind == JsonValueKind.String
                ? nameValue.GetString() ?? "" : "";
            return new WorkoutReviewItemDTO(id, name, null, null, [],
                new WorkoutImportProvenanceGetDTO(ImportSourceType.File, null, null, null, null, null, null, DateTimeOffset.UnixEpoch),
                DataOrigin.Imported, null, VisibilityScope.Private, null)
            {
                MappingError = $"Invalid workout fields: {exception.Message}", RawFingerprint = rawFingerprint
            };
        }
    }

    public override void Write(Utf8JsonWriter writer, WorkoutReviewItemDTO value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new WireItem(value.Id, value.Name, value.Description, value.EstimatedDuration,
            value.Blocks, value.Provenance, value.Origin, value.OwnerUserId, value.Visibility, value.UpdateTargetId,
            value.PendingCorrections, value.ElementIdentities), options);
}

