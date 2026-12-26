using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Workout;

public sealed record WorkoutImportTranslation(string LanguageCode, string Content);

public sealed record WorkoutImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    string Origin, Guid? OwnerUserId, string? VisibilityScope, string? EstimatedDuration, string Blocks,
    IReadOnlyList<WorkoutImportTranslation> Translations);

public sealed record WorkoutImportEntry(
    string ItemId, int Index, string SourceJson, WorkoutImportValues? Input,
    SeedAction? EffectiveAction, ImportItemStatus Status, WorkoutImportValues? Existing,
    WorkoutImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors);

public sealed record WorkoutImportPreviewResult(IReadOnlyList<WorkoutImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record WorkoutImportBatchResult(bool Committed, IReadOnlyList<WorkoutImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewWorkoutImportQuery(string Json, SeedImportMode Mode)
    : IRequest<Result<WorkoutImportPreviewResult>>;

public sealed record ExecuteWorkoutImportCommand(string Json, SeedImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<WorkoutImportBatchResult>>;

public interface IWorkoutImportService
{
    Task<WorkoutImportPreviewResult> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct);
    Task<WorkoutImportBatchResult> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
