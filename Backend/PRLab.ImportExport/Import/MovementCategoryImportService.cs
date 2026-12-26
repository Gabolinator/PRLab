using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.MovementCategory;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Import;

public sealed class MovementCategoryImportService(MovementCategoryInteractiveImport importer) : IMovementCategoryImportService
{
    public async Task<MovementCategoryImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new MovementCategoryImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<MovementCategoryImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new MovementCategoryImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static MovementCategoryImportEntry Map(EntityImportItem<MovementCategoryImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Entity, item.Existing?.Translations),
        MapValues(item.Resolved?.Entity, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static MovementCategoryImportValues? MapValues(MovementCategoryImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content, item.BaseMovementCategory, item.Origin, item.OwnerUserId, item.VisibilityScope, translations?.Select(translation => new MovementCategoryImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);
}
