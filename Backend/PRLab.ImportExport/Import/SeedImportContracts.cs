using PRLab.Application.Models.DB.Seeding;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Import;

internal sealed record SeedImportIdentity(Guid? Id, string Name, string NameKey, SeedAction Action);

public sealed record SeedImportSnapshot<TDto>(TDto Entity, IReadOnlyList<DescriptionTranslationSeedJsonDto> Translations);

public sealed record SeedImportItem<TDto>(string ItemId, int Index, string SourceJson, TDto? Input,
    SeedAction? EffectiveAction, SeedImportStatus Status, SeedImportSnapshot<TDto>? Existing,
    SeedImportSnapshot<TDto>? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors) where TDto : class;

public sealed record SeedImportPreview<TDto>(IReadOnlyList<SeedImportItem<TDto>> Items, IReadOnlyList<string> Errors) where TDto : class;

public sealed record SeedImportExecutionResult<TDto>(bool Committed, IReadOnlyList<SeedImportItem<TDto>> Items,
    IReadOnlyList<string> Errors) where TDto : class;
