using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.API.DTO.Shared.Muscle;

public record MuscleSummaryDTO(
    Guid Id,
    string Name,
    string? LatinName,
    BodySection BodySection);