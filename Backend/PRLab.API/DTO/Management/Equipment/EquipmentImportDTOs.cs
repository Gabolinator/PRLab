using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Equipment;

public sealed record EquipmentImportPreviewDTO(string Json, SeedImportMode Mode);
public sealed record EquipmentImportExecuteDTO(string Json, SeedImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record EquipmentImportTranslationDTO(string LanguageCode, string Content);

public sealed record EquipmentImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description,
    IReadOnlyList<string> Aliases, IReadOnlyList<EquipmentConfigurationType> SupportedConfigurationTypes,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope, IReadOnlyList<EquipmentImportTranslationDTO> Translations);

public sealed record EquipmentImportEntryDTO(
    string ItemId, int Index, string SourceJson, EquipmentImportValuesDTO? Input,
    SeedAction? EffectiveAction, ImportItemStatus Status, EquipmentImportValuesDTO? Existing,
    EquipmentImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors);

public sealed record EquipmentImportPreviewResultDTO(IReadOnlyList<EquipmentImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record EquipmentImportBatchResultDTO(bool Committed, IReadOnlyList<EquipmentImportEntryDTO> Items, IReadOnlyList<string> Errors);
