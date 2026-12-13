using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Description;

public record DescriptionSummaryDTO(
    DescriptionId Id,
    string Content)
{
}