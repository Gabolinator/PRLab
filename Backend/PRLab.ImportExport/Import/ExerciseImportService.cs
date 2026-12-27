using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Exercise;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.Import;

public sealed class ExerciseImportService(ExerciseInteractiveImport importer) : IExerciseImportService
{
    public async Task<ExerciseImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
    {
        var preview = await importer.PreviewAsync(json, options, ct);
        return new ExerciseImportPreviewResult(preview.Items.Select(Map).ToArray(), preview.Errors);
    }

    public async Task<ExerciseImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await importer.ExecuteAsync(json, options, ids, ct);
        return new ExerciseImportBatchResult(result.Committed, result.Items.Select(Map).ToArray(), result.Errors);
    }

    private static ExerciseImportEntry Map(EntityImportItem<ExerciseImportJsonDto> item) => new(
        item.ItemId, item.Index, item.SourceJson, MapValues(item.Input), item.EffectiveAction,
        Enum.Parse<ImportItemStatus>(item.Status.ToString()), MapValues(item.Existing?.Entity, item.Existing?.Translations),
        MapValues(item.Resolved?.Entity, item.Resolved?.Translations), item.ChangedFields, item.Errors) { Warnings = item.Warnings };

    private static ExerciseImportValues? MapValues(ExerciseImportJsonDto? item, IReadOnlyList<DescriptionTranslationImportJsonDto>? translations = null) => item is null ? null : new(
        item.Id, item.Name, item.NameKey, item.Description?.Content, item.Aliases ?? [],
        item.Origin.ToString(), item.OwnerUserId, item.VisibilityScope?.ToString(),
        item.Steps.Select(step => new ExerciseImportStep(step.Id, step.Sequence,
            step.Movement.Name ?? step.Movement.NameKey ?? step.Movement.Id.ToString()!, Serialize(step.Target)!,
            Serialize(step.LoadTarget), Serialize(step.RestBetweenReps), Serialize(step.TransitionAfterStep),
            step.EquipmentConfigurations?.Select(configuration => Serialize(configuration)!).ToArray() ?? [],
            step.AssistanceConfigurations?.Select(configuration => Serialize(configuration)!).ToArray() ?? [],
            Serialize(step.ExecutionDetails), step.SideExecution?.ToString(), Serialize(step.MeasurementTargets))).ToArray(),
        translations?.Select(translation => new ExerciseImportTranslation(translation.LanguageCode, translation.Content)).ToArray() ?? []);

    private static readonly System.Text.Json.JsonSerializerOptions PreviewJsonOptions = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private static string? Serialize<T>(T? value) => value is null ? null : System.Text.Json.JsonSerializer.Serialize(value, PreviewJsonOptions);
}
