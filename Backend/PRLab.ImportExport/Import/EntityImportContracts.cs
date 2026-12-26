using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Import;

internal sealed record EntityImportIdentity(Guid? Id, string Name, string NameKey, ImportOperation Action);

public sealed record EntityImportSnapshot<TDto>(TDto Entity, IReadOnlyList<DescriptionTranslationImportJsonDto> Translations);

public sealed record EntityImportItem<TDto>(string ItemId, int Index, string SourceJson, TDto? Input,
    ImportOperation? EffectiveAction, EntityImportStatus Status, EntityImportSnapshot<TDto>? Existing,
    EntityImportSnapshot<TDto>? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors) where TDto : class
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record EntityImportPreview<TDto>(IReadOnlyList<EntityImportItem<TDto>> Items, IReadOnlyList<string> Errors) where TDto : class;

public sealed record EntityImportExecutionResult<TDto>(bool Committed, IReadOnlyList<EntityImportItem<TDto>> Items,
    IReadOnlyList<string> Errors) where TDto : class;
