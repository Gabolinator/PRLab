using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Movement;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Movement;

namespace PRLab.ImportExport.Import;

public sealed class MovementImportService(MovementInteractiveImport importer) : IMovementImportService
{
    public async Task<MovementImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new MovementImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<MovementImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new MovementImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static MovementImportEntry Map(EntityImportItem<MovementImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Entity, item.Existing?.Translations),
        MapValues(item.Resolved?.Entity, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static MovementImportValues? MapValues(MovementImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content,
        Reference(item.Category), item.Aliases ?? [], item.DefaultWorkTargetType.ToString(),
        (item.AllowedWorkTargetTypes ?? []).Select(value => value.ToString()).ToArray(),
        (item.AllowedLoadTargetTypes ?? []).Select(value => value.ToString()).ToArray(),
        (item.EquipmentRequirements ?? []).Select(value => $"{value.GroupKey} ({value.Kind}): {string.Join(", ", value.Options.Select(Reference))}").ToArray(),
        (item.Muscles ?? []).Select(value => $"{value.Name ?? value.NameKey ?? value.Id.ToString()} ({value.Role})").ToArray(),
        item.PrimaryPattern?.ToString(), (item.Patterns ?? []).Select(value => value.ToString()).ToArray(), item.Technique?.ToString(),
        (item.ExecutionPositions ?? []).Select(value => $"{value.Name} [{value.Id}] ({value.PositionType}; pause: {value.SupportsPause}; hold: {value.SupportsIsometricHold})").ToArray(),
        (item.DefaultExecutionPositions ?? []).Select(value => $"{value.Intent}: {value.PositionId}").ToArray(),
        item.Laterality.ToString(), item.VariantOf is null ? null : Reference(item.VariantOf),
        item.Origin.ToString(), item.OwnerUserId, item.VisibilityScope?.ToString(),
        translations?.Select(translation => new MovementImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);

    private static string Reference(EntityReferenceJsonDto? reference) =>
        reference?.Name ?? reference?.NameKey ?? reference?.Id?.ToString() ?? "Unresolved reference";
}
