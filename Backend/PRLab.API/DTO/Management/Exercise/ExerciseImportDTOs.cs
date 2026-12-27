using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExerciseImportPreviewDTO(string Json, EntityImportMode Mode);
public sealed record ExerciseImportExecuteDTO(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds);

public sealed record ExerciseImportTranslationDTO(string LanguageCode, string Content);

public sealed record ExerciseImportStepDTO(
    Guid? Id, int Sequence, string Movement, string Target, string? LoadTarget,
    string? RestBetweenReps, string? TransitionAfterStep, IReadOnlyList<string> EquipmentConfigurations,
    IReadOnlyList<string> AssistanceConfigurations, string? ExecutionDetails, string? SideExecution = null, string? MeasurementTargets = null);

public sealed record ExerciseImportValuesDTO(
    Guid? Id, string Name, string NameKey, string? Description, IReadOnlyList<string> Aliases,
    string Origin, Guid? OwnerUserId, string? VisibilityScope, IReadOnlyList<ExerciseImportStepDTO> Steps,
    IReadOnlyList<ExerciseImportTranslationDTO> Translations);

public sealed record ExerciseImportEntryDTO(
    string ItemId, int Index, string SourceJson, ExerciseImportValuesDTO? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, ExerciseImportValuesDTO? Existing,
    ExerciseImportValuesDTO? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record ExerciseImportPreviewResultDTO(IReadOnlyList<ExerciseImportEntryDTO> Items, IReadOnlyList<string> Errors);
public sealed record ExerciseImportBatchResultDTO(bool Committed, IReadOnlyList<ExerciseImportEntryDTO> Items, IReadOnlyList<string> Errors);
