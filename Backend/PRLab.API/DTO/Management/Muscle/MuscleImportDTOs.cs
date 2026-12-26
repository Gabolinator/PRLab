using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Muscle;

public sealed record MuscleImportPreviewDTO(string Json, EntityImportMode Mode);
public sealed record MuscleImportExecuteDTO(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record MuscleImportTranslationDTO(string LanguageCode, string Content);

public sealed record MuscleImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description,
    string? LatinName, BodySection BodySection, IReadOnlyList<string> Aliases, IReadOnlyList<string> Functions, IReadOnlyList<string> Antagonists,
    IReadOnlyList<MuscleImportTranslationDTO> Translations);

public sealed record MuscleImportEntryDTO(
    string ItemId, int Index, string SourceJson, MuscleImportValuesDTO? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, MuscleImportValuesDTO? Existing,
    MuscleImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record MuscleImportPreviewResultDTO(IReadOnlyList<MuscleImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record MuscleImportBatchResultDTO(bool Committed, IReadOnlyList<MuscleImportEntryDTO> Items, IReadOnlyList<string> Errors);
