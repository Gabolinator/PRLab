using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Equipment;

public enum SeedImportMode { RespectSeedActions, CreateOrUpdate, FullReseed }

public enum ImportItemStatus
{
    Create, Update, Unchanged, Ignored, Invalid, Conflict, NotSelected, NotExecuted, OutcomeUnknown
}

public sealed record EquipmentImportTranslation(string LanguageCode, string Content);

public sealed record EquipmentImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    IReadOnlyList<string> Aliases, IReadOnlyList<EquipmentConfigurationType> SupportedConfigurationTypes,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope, IReadOnlyList<EquipmentImportTranslation> Translations);

public sealed record EquipmentImportEntry(
    string ItemId, int Index, string SourceJson, EquipmentImportValues? Input,
    SeedAction? EffectiveAction, ImportItemStatus Status, EquipmentImportValues? Existing,
    EquipmentImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors);

public sealed record EquipmentImportPreviewResult(IReadOnlyList<EquipmentImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record EquipmentImportBatchResult(bool Committed, IReadOnlyList<EquipmentImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewEquipmentImportQuery(string Json, SeedImportMode Mode)
    : IRequest<Result<EquipmentImportPreviewResult>>;

public sealed record ExecuteEquipmentImportCommand(string Json, SeedImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<EquipmentImportBatchResult>>;

public interface IEquipmentImportService
{
    Task<EquipmentImportPreviewResult> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct);
    Task<EquipmentImportBatchResult> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
