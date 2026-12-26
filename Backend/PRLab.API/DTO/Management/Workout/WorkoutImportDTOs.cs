using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Workout;

public sealed record WorkoutImportPreviewDTO(string Json, EntityImportMode Mode);
public sealed record WorkoutImportExecuteDTO(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record WorkoutImportTranslationDTO(string LanguageCode, string Content);

public sealed record WorkoutImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description,
    string Origin, Guid? OwnerUserId, string? VisibilityScope, string? EstimatedDuration, string Blocks,
    IReadOnlyList<WorkoutImportTranslationDTO> Translations);

public sealed record WorkoutImportEntryDTO(
    string ItemId, int Index, string SourceJson, WorkoutImportValuesDTO? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, WorkoutImportValuesDTO? Existing,
    WorkoutImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record WorkoutImportPreviewResultDTO(IReadOnlyList<WorkoutImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record WorkoutImportBatchResultDTO(bool Committed, IReadOnlyList<WorkoutImportEntryDTO> Items, IReadOnlyList<string> Errors);
