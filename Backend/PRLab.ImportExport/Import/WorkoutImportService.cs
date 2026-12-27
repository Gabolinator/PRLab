using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Workout;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.Import;

public sealed class WorkoutImportService(WorkoutInteractiveImport importer) : IWorkoutImportService
{
    public async Task<WorkoutImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new WorkoutImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<WorkoutImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new WorkoutImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    internal static WorkoutImportEntry Map(EntityImportItem<WorkoutImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Entity, item.Existing?.Translations),
        MapValues(item.Resolved?.Entity, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static WorkoutImportValues? MapValues(WorkoutImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content,
        item.Origin.ToString(), item.OwnerUserId, item.VisibilityScope?.ToString(),
        Serialize(item.EstimatedDuration), Serialize(item.Blocks)!,
        translations?.Select(translation => new WorkoutImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);

    private static readonly System.Text.Json.JsonSerializerOptions PreviewJsonOptions = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private static string? Serialize<T>(T? value) => value is null ? null : System.Text.Json.JsonSerializer.Serialize(value, PreviewJsonOptions);
}
