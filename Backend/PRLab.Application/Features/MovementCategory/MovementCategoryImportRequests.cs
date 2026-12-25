using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.MovementCategory;

public sealed record MovementCategoryImportTranslation(string LanguageCode, string Content);

public sealed record MovementCategoryImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    BaseMovementCategory BaseMovementCategory,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope, IReadOnlyList<MovementCategoryImportTranslation> Translations);

public sealed record MovementCategoryImportEntry(
    string ItemId, int Index, string SourceJson, MovementCategoryImportValues? Input,
    SeedAction? EffectiveAction, ImportItemStatus Status, MovementCategoryImportValues? Existing,
    MovementCategoryImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors);

public sealed record MovementCategoryImportPreviewResult(IReadOnlyList<MovementCategoryImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record MovementCategoryImportBatchResult(bool Committed, IReadOnlyList<MovementCategoryImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewMovementCategoryImportQuery(string Json, SeedImportMode Mode)
    : IRequest<Result<MovementCategoryImportPreviewResult>>;

public sealed record ExecuteMovementCategoryImportCommand(string Json, SeedImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<MovementCategoryImportBatchResult>>;

public interface IMovementCategoryImportService
{
    Task<MovementCategoryImportPreviewResult> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct);
    Task<MovementCategoryImportBatchResult> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
