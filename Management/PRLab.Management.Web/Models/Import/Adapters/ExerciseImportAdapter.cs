using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Models.Import.Adapters;

public sealed class ExerciseImportAdapter(IManagementExercisesClient client) : IEntityImportAdapter
{
    public EntityType EntityType => EntityType.Exercise;

    public async Task<ImportPreview> PreviewAsync(string json, EntityImportMode mode, CancellationToken ct)
    {
        var result = await client.PreviewExerciseImportAsync(new ExerciseImportPreviewDTO { Json = json, Mode = mode }, ct);
        return new ImportPreview(result.Items.Select(item => Map(item, false)).ToArray(), result.Errors.ToArray());
    }

    public async Task<ImportBatch> ExecuteAsync(string json, EntityImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await client.ExecuteExerciseImportAsync(
            new ExerciseImportExecuteDTO { Json = json, Mode = mode, SelectedItemIds = ids.ToArray() }, ct);
        return new ImportBatch(result.Committed, result.Items.Select(item => Map(item, result.Committed)).ToArray(), result.Errors.ToArray());
    }

    public void Refresh(IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new ExerciseImportCommittedAction());
        dispatcher.Dispatch(new LoadExerciseAction());
    }

    private static ImportRow Map(ExerciseImportEntryDTO item, bool committed)
    {
        var values = item.Resolved ?? item.Existing ?? item.Input;
        var name = string.IsNullOrWhiteSpace(values?.Name) ? $"Entry {item.Index + 1}" : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? "—",
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(ExerciseImportValuesDTO? value) => value is null ? [] :
    [
        new("ID", value.Id?.ToString() ?? "—"),
        new("Name", value.Name ?? "—"),
        new("NameKey", value.NameKey ?? "—"),
        new("Description", value.Description ?? "—"),
        new("Aliases", string.Join(", ", value.Aliases ?? [])),
        new("Origin", value.Origin ?? ""),
        new("Owner", value.OwnerUserId?.ToString() ?? ""),
        new("Visibility", value.VisibilityScope ?? ""),
        ..(value.Steps ?? []).SelectMany(StepProperties),
        ..(value.Translations ?? []).Select(translation => new ImportProperty("Description (" + translation.LanguageCode + ")", translation.Content))
    ];
    private static IEnumerable<ImportProperty> StepProperties(ExerciseImportStepDTO step)
    {
        var prefix = $"Step {step.Sequence}";
        return [new(prefix + " ID", step.Id?.ToString() ?? ""), new(prefix + " Movement", step.Movement ?? ""),
            new(prefix + " Target", step.Target ?? ""), new(prefix + " Side execution", step.SideExecution ?? ""), new(prefix + " Load", step.LoadTarget ?? ""),
            new(prefix + " Measurement targets", step.MeasurementTargets ?? ""),
            new(prefix + " Rest between reps", step.RestBetweenReps ?? ""), new(prefix + " Transition", step.TransitionAfterStep ?? ""),
            new(prefix + " Equipment", string.Join(", ", step.EquipmentConfigurations ?? [])),
            new(prefix + " Assistance", string.Join(", ", step.AssistanceConfigurations ?? [])),
            new(prefix + " Execution", step.ExecutionDetails ?? "")];
    }
}
