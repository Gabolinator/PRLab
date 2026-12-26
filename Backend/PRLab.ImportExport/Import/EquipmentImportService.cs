using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Import;

public sealed class EquipmentImportService(EquipmentInteractiveImport importer) : IEquipmentImportService
{
    public async Task<EquipmentImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new EquipmentImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<EquipmentImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new EquipmentImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static EquipmentImportEntry Map(EquipmentImportItem item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Equipment, item.Existing?.Translations),
        MapValues(item.Resolved?.Equipment, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static EquipmentImportValues? MapValues(EquipmentImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content, item.Aliases ?? [],
        item.SupportedConfigurationTypes ?? [], item.Origin, item.OwnerUserId, item.VisibilityScope, translations?.Select(translation => new EquipmentImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);
}
