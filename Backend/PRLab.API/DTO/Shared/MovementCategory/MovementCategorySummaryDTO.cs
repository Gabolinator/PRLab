using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Shared.MovementCategory;

public record MovementCategorySummaryDTO(
    MovementCategoryId Id,
    string Name);