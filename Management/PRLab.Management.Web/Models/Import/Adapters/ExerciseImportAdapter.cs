using Fluxor;
using PRLab.Management.Web.Common.Localization;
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
        var name = string.IsNullOrWhiteSpace(values?.Name) ? ManagementTexts.Import.EntryName(item.Index + 1) : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? ManagementTexts.Common.MissingValue,
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(ExerciseImportValuesDTO? value) => value is null ? [] :
    [
        new(ManagementTexts.Fields.Id, value.Id?.ToString() ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Name, value.Name ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Import.NameKey, value.NameKey ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Description, value.Description ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Aliases, string.Join(", ", value.Aliases ?? [])),
        new(ManagementTexts.Fields.Origin, value.Origin ?? ""),
        new(ManagementTexts.Fields.Owner, value.OwnerUserId?.ToString() ?? ""),
        new(ManagementTexts.Fields.Visibility, value.VisibilityScope ?? ""),
        ..(value.Steps ?? []).SelectMany(StepProperties),
        ..(value.Translations ?? []).Select(translation => new ImportProperty(ManagementTexts.Import.TranslatedDescription(translation.LanguageCode), translation.Content))
    ];
    private static IEnumerable<ImportProperty> StepProperties(ExerciseImportStepDTO step)
    {
        var prefix = ManagementTexts.Import.StepName(step.Sequence);
        return [new(prefix + " " + ManagementTexts.Fields.Id, step.Id?.ToString() ?? ""), new(prefix + " " + ManagementTexts.Fields.Movement, step.Movement ?? ""),
            new(prefix + " " + ManagementTexts.Fields.Target, step.Target ?? ""), new(prefix + " " + ManagementTexts.Fields.SideExecution, step.SideExecution ?? ""), new(prefix + " " + ManagementTexts.Fields.Load, step.LoadTarget ?? ""),
            new(prefix + " " + ManagementTexts.Fields.MeasurementTargets, step.MeasurementTargets ?? ""),
            new(prefix + " " + ManagementTexts.Fields.RestBetweenRepsShort, step.RestBetweenReps ?? ""), new(prefix + " " + ManagementTexts.Fields.Transition, step.TransitionAfterStep ?? ""),
            new(prefix + " " + ManagementTexts.Fields.Equipment, string.Join(", ", step.EquipmentConfigurations ?? [])),
            new(prefix + " " + ManagementTexts.Fields.Assistance, string.Join(", ", step.AssistanceConfigurations ?? [])),
            new(prefix + " " + ManagementTexts.Fields.Execution, step.ExecutionDetails ?? "")];
    }
}
