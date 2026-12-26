using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.MovementCategory;

public sealed record MovementCategoryImportPreviewDTO(string Json, EntityImportMode Mode);
public sealed record MovementCategoryImportExecuteDTO(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record MovementCategoryImportTranslationDTO(string LanguageCode, string Content);

public sealed record MovementCategoryImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description,
    BaseMovementCategory BaseMovementCategory,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope, IReadOnlyList<MovementCategoryImportTranslationDTO> Translations);

public sealed record MovementCategoryImportEntryDTO(
    string ItemId, int Index, string SourceJson, MovementCategoryImportValuesDTO? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, MovementCategoryImportValuesDTO? Existing,
    MovementCategoryImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record MovementCategoryImportPreviewResultDTO(IReadOnlyList<MovementCategoryImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record MovementCategoryImportBatchResultDTO(bool Committed, IReadOnlyList<MovementCategoryImportEntryDTO> Items, IReadOnlyList<string> Errors);
