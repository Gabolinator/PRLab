using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Equipment;

public sealed record EquipmentImportTranslation(string LanguageCode, string Content);

public sealed record EquipmentImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    IReadOnlyList<string> Aliases, IReadOnlyList<EquipmentConfigurationType> SupportedConfigurationTypes,
    DataOrigin Origin, Guid? OwnerUserId, VisibilityScope? VisibilityScope, IReadOnlyList<EquipmentImportTranslation> Translations);

public sealed record EquipmentImportEntry(
    string ItemId, int Index, string SourceJson, EquipmentImportValues? Input,
    ImportOperation? EffectiveAction, ImportItemStatus Status, EquipmentImportValues? Existing,
    EquipmentImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record EquipmentImportPreviewResult(IReadOnlyList<EquipmentImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record EquipmentImportBatchResult(bool Committed, IReadOnlyList<EquipmentImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewEquipmentImportQuery(string Json, EntityImportMode Mode)
    : IRequest<Result<EquipmentImportPreviewResult>>;

public sealed record ExecuteEquipmentImportCommand(string Json, EntityImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<EquipmentImportBatchResult>>;

public interface IEquipmentImportService
{
    Task<EquipmentImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct);
    Task<EquipmentImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
