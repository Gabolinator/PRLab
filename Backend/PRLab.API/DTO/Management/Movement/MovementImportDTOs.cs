using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Movement;

public sealed record MovementImportPreviewDTO(string Json, EntityImportMode Mode);
public sealed record MovementImportExecuteDTO(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record MovementImportTranslationDTO(string LanguageCode, string Content);

public sealed record MovementImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description,
    string Category, IReadOnlyList<string> Aliases, string DefaultWorkTargetType,
    IReadOnlyList<string> AllowedWorkTargetTypes, IReadOnlyList<string> AllowedLoadTargetTypes,
    IReadOnlyList<string> EquipmentRequirements, IReadOnlyList<string> Muscles,
    string? PrimaryPattern, IReadOnlyList<string> Patterns, string? Technique,
    IReadOnlyList<string> ExecutionPositions, IReadOnlyList<string> DefaultExecutionPositions,
    string Laterality, string? VariantOf, string Origin, Guid? OwnerUserId, string? VisibilityScope,
    IReadOnlyList<MovementImportTranslationDTO> Translations);

public sealed record MovementImportEntryDTO(
    string ItemId, int Index, string SourceJson, MovementImportValuesDTO? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, MovementImportValuesDTO? Existing,
    MovementImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record MovementImportPreviewResultDTO(IReadOnlyList<MovementImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record MovementImportBatchResultDTO(bool Committed, IReadOnlyList<MovementImportEntryDTO> Items, IReadOnlyList<string> Errors);
