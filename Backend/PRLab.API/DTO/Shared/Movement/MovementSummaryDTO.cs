using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Shared.Movement;

public record MovementSummaryDTO(
    MovementId Id,
    string Name,
    PRLab.Domain.Model.Value.Enum.Movement.MovementTechnique? Technique = null);