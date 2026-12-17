using PRLab.Domain.Utilities;

namespace PRLab.API.DTO.Management.Description;

public record DescriptionGetDTO
{
    public Guid Id { get; init; }

    public LocalizationHelper.Language? RequestedLanguage { get; init; }

    public LocalizationHelper.Language ResolvedLanguage { get; init; }

    public string Content { get; init; } = string.Empty;
}