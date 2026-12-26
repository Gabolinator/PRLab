using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Muscle;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Muscle;

namespace PRLab.ImportExport.Import;

public sealed class MuscleImportService(MuscleInteractiveImport importer) : IMuscleImportService
{
    public async Task<MuscleImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new MuscleImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<MuscleImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new MuscleImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static MuscleImportEntry Map(EntityImportItem<MuscleImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Entity, item.Existing?.Translations),
        MapValues(item.Resolved?.Entity, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static MuscleImportValues? MapValues(MuscleImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content, item.LatinName, item.BodySection, item.Aliases ?? [], item.Functions.Select(value => $"{value.Function} ({value.Role})").ToArray(), item.Antagonists.Select(value => value.Name ?? value.NameKey ?? value.Id.ToString()!).ToArray(), translations?.Select(translation => new MuscleImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);
}
