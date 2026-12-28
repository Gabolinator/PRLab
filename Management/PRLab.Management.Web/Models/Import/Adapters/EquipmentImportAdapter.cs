using Fluxor;
using PRLab.Management.Web.Common.Localization;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Models.Import.Adapters;

public sealed class EquipmentImportAdapter(IManagementEquipmentClient client) : IEntityImportAdapter
{
    public EntityType EntityType => EntityType.Equipment;

    public async Task<ImportPreview> PreviewAsync(string json, EntityImportMode mode, CancellationToken ct)
    {
        var result = await client.PreviewEquipmentImportAsync(new EquipmentImportPreviewDTO { Json = json, Mode = mode }, ct);
        return new ImportPreview(result.Items.Select(item => Map(item, false)).ToArray(), result.Errors.ToArray());
    }

    public async Task<ImportBatch> ExecuteAsync(string json, EntityImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await client.ExecuteEquipmentImportAsync(
            new EquipmentImportExecuteDTO { Json = json, Mode = mode, SelectedItemIds = ids.ToArray() }, ct);
        return new ImportBatch(result.Committed, result.Items.Select(item => Map(item, result.Committed)).ToArray(), result.Errors.ToArray());
    }

    public void Refresh(IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new EquipmentImportCommittedAction());
        dispatcher.Dispatch(new LoadEquipmentAction());
    }

    private static ImportRow Map(EquipmentImportEntryDTO item, bool committed)
    {
        var values = item.Resolved ?? item.Existing ?? item.Input;
        var name = string.IsNullOrWhiteSpace(values?.Name) ? ManagementTexts.Import.EntryName(item.Index + 1) : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? ManagementTexts.Common.MissingValue,
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(EquipmentImportValuesDTO? value) => value is null ? [] :
    [
        new(ManagementTexts.Fields.Id, value.Id?.ToString() ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Name, value.Name ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Import.NameKey, value.NameKey ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Description, value.Description ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Aliases, string.Join(", ", value.Aliases ?? [])),
        new(ManagementTexts.Fields.SupportedConfigurations, string.Join(", ", value.SupportedConfigurationTypes ?? [])),
        new(ManagementTexts.Fields.Origin, value.Origin.ToString()),
        new(ManagementTexts.Fields.Owner, value.OwnerUserId?.ToString() ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Visibility, value.VisibilityScope?.ToString() ?? ManagementTexts.Common.MissingValue),
        ..(value.Translations ?? []).Select(translation => new ImportProperty(ManagementTexts.Import.TranslatedDescription(translation.LanguageCode), translation.Content))
    ];
}
