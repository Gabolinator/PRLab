using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Shared.Exercise.Relation;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RepExecutionDetailsDTO
{
    public RepPhaseExecutionDetailsDTO? Eccentric { get; init; }
    public RepPhaseExecutionDetailsDTO? Concentric { get; init; }
    public IReadOnlyList<RepPositionExecutionDetailsDTO> PositionExecutions { get; init; } = [];
    public string? Intent { get; init; }
}

public sealed record RepPhaseExecutionDetailsDTO(RepPhaseExecutionIntent? Intent, int? DurationSeconds);

public sealed record RepPositionExecutionDetailsDTO(
    MovementExecutionPositionId PositionId, RepPositionExecutionIntent Intent, int? DurationSeconds);