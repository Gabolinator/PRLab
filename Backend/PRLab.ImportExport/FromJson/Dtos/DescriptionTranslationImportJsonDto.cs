using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Join;

namespace PRLab.ImportExport.FromJson.Dtos;

public sealed record DescriptionTranslationImportJsonDto
{
    public string LanguageCode { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
    
    public ImportOperation Action { get; init; } = ImportOperation.Ignore;

    public static DescriptionTranslationImportJsonDto FromTranslation(
        DescriptionTranslation translation)
    {
        ArgumentNullException.ThrowIfNull(translation);

        return new DescriptionTranslationImportJsonDto
        {
            LanguageCode = translation.LanguageCode,
            Content = translation.Content ?? string.Empty,
        };
    }
}