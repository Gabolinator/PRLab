using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Movement;

public sealed record MovementImportTranslation(string LanguageCode, string Content);

public sealed record MovementImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    string Category, IReadOnlyList<string> Aliases, string DefaultWorkTargetType,
    IReadOnlyList<string> AllowedWorkTargetTypes, IReadOnlyList<string> AllowedLoadTargetTypes,
    IReadOnlyList<string> EquipmentRequirements, IReadOnlyList<string> Muscles,
    string? PrimaryPattern, IReadOnlyList<string> Patterns, string? Technique,
    IReadOnlyList<string> ExecutionPositions, IReadOnlyList<string> DefaultExecutionPositions,
    string Laterality, string? VariantOf, string Origin, Guid? OwnerUserId, string? VisibilityScope,
    IReadOnlyList<MovementImportTranslation> Translations);

public sealed record MovementImportEntry(
    string ItemId, int Index, string SourceJson, MovementImportValues? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, MovementImportValues? Existing,
    MovementImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record MovementImportPreviewResult(IReadOnlyList<MovementImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record MovementImportBatchResult(bool Committed, IReadOnlyList<MovementImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewMovementImportQuery(string Json, EntityImportMode Mode)
    : IRequest<Result<MovementImportPreviewResult>>;

public sealed record ExecuteMovementImportCommand(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<MovementImportBatchResult>>;

public interface IMovementImportService
{
    Task<MovementImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct);
    Task<MovementImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
