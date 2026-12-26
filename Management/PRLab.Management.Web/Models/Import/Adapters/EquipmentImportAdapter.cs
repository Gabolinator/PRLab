using Fluxor;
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
        var name = string.IsNullOrWhiteSpace(values?.Name) ? $"Entry {item.Index + 1}" : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? "—",
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(EquipmentImportValuesDTO? value) => value is null ? [] :
    [
        new("ID", value.Id?.ToString() ?? "—"),
        new("Name", value.Name ?? "—"),
        new("NameKey", value.NameKey ?? "—"),
        new("Description", value.Description ?? "—"),
        new("Aliases", string.Join(", ", value.Aliases ?? [])),
        new("Supported configurations", string.Join(", ", value.SupportedConfigurationTypes ?? [])),
        new("Origin", value.Origin.ToString()),
        new("Owner", value.OwnerUserId?.ToString() ?? "—"),
        new("Visibility", value.VisibilityScope?.ToString() ?? "—"),
        ..(value.Translations ?? []).Select(translation => new ImportProperty("Description (" + translation.LanguageCode + ")", translation.Content))
    ];
}
