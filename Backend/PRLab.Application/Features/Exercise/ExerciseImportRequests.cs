using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Exercise;

public sealed record ExerciseImportTranslation(string LanguageCode, string Content);

public sealed record ExerciseImportStep(
    Guid? Id, int Sequence, string Movement, string Target, string? LoadTarget,
    string? RestBetweenReps, string? TransitionAfterStep, IReadOnlyList<string> EquipmentConfigurations,
    IReadOnlyList<string> AssistanceConfigurations, string? ExecutionDetails, string? SideExecution = null, string? MeasurementTargets = null);

public sealed record ExerciseImportValues(
    Guid? Id, string Name, string NameKey, string? Description, IReadOnlyList<string> Aliases,
    string Origin, Guid? OwnerUserId, string? VisibilityScope, IReadOnlyList<ExerciseImportStep> Steps,
    IReadOnlyList<ExerciseImportTranslation> Translations);

public sealed record ExerciseImportEntry(
    string ItemId, int Index, string SourceJson, ExerciseImportValues? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, ExerciseImportValues? Existing,
    ExerciseImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record ExerciseImportPreviewResult(IReadOnlyList<ExerciseImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record ExerciseImportBatchResult(bool Committed, IReadOnlyList<ExerciseImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewExerciseImportQuery(string Json, EntityImportMode Mode)
    : IRequest<Result<ExerciseImportPreviewResult>>;

public sealed record ExecuteExerciseImportCommand(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<ExerciseImportBatchResult>>;

public interface IExerciseImportService
{
    Task<ExerciseImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct);
    Task<ExerciseImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
