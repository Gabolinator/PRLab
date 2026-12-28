using Fluxor;
using PRLab.Management.Web.Common.Localization;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Models.Import.Adapters;

public sealed class MuscleImportAdapter(IManagementMusclesClient client) : IEntityImportAdapter
{
    public EntityType EntityType => EntityType.Muscle;

    public async Task<ImportPreview> PreviewAsync(string json, EntityImportMode mode, CancellationToken ct)
    {
        var result = await client.PreviewMuscleImportAsync(new MuscleImportPreviewDTO { Json = json, Mode = mode }, ct);
        return new ImportPreview(result.Items.Select(item => Map(item, false)).ToArray(), result.Errors.ToArray());
    }

    public async Task<ImportBatch> ExecuteAsync(string json, EntityImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await client.ExecuteMuscleImportAsync(
            new MuscleImportExecuteDTO { Json = json, Mode = mode, SelectedItemIds = ids.ToArray() }, ct);
        return new ImportBatch(result.Committed, result.Items.Select(item => Map(item, result.Committed)).ToArray(), result.Errors.ToArray());
    }

    public void Refresh(IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new MuscleImportCommittedAction());
        dispatcher.Dispatch(new LoadMuscleAction());
    }

    private static ImportRow Map(MuscleImportEntryDTO item, bool committed)
    {
        var values = item.Resolved ?? item.Existing ?? item.Input;
        var name = string.IsNullOrWhiteSpace(values?.Name) ? ManagementTexts.Import.EntryName(item.Index + 1) : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? ManagementTexts.Common.MissingValue,
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(MuscleImportValuesDTO? value) => value is null ? [] :
    [
        new(ManagementTexts.Fields.Id, value.Id?.ToString() ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Name, value.Name ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Import.NameKey, value.NameKey ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Description, value.Description ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.LatinName, value.LatinName ?? ""),
        new(ManagementTexts.Fields.BodySection, value.BodySection.ToString()),
        new(ManagementTexts.Fields.Aliases, string.Join(", ", value.Aliases)),
        new(ManagementTexts.Fields.Functions, string.Join(", ", value.Functions)),
        new(ManagementTexts.Fields.Antagonists, string.Join(", ", value.Antagonists)),
        ..(value.Translations ?? []).Select(translation => new ImportProperty(ManagementTexts.Import.TranslatedDescription(translation.LanguageCode), translation.Content))
    ];
}
