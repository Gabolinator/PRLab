using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.ImportExport.FromJson.Dtos.Movement;

public sealed record MovementDefaultExecutionPositionSeedJsonDto(
    RepPositionExecutionIntent Intent,
    Guid PositionId);
