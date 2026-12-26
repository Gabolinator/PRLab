using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.ImportExport.FromJson.Dtos.Movement;

public sealed record MovementDefaultExecutionPositionImportJsonDto(
    RepPositionExecutionIntent Intent,
    Guid PositionId);
