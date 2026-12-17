using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.API.DTO.Management.Movement.Relation;

public sealed record MovementDefaultExecutionPositionGetDTO(
    RepPositionExecutionIntent Intent,
    Guid PositionId);

public sealed record MovementDefaultExecutionPositionPostDTO(
    RepPositionExecutionIntent Intent,
    string PositionName);

public sealed record MovementDefaultExecutionPositionPutDTO
{
    public required Guid PositionId { get; init; }
}
