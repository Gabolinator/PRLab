using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementDefaultExecutionPositionGetDTO(
    RepPositionExecutionIntent Intent,
    MovementExecutionPositionId PositionId);

public sealed record MovementDefaultExecutionPositionPostDTO(
    RepPositionExecutionIntent Intent,
    string PositionName);

public sealed record MovementDefaultExecutionPositionPutDTO
{
    public required MovementExecutionPositionId PositionId { get; init; }
}
