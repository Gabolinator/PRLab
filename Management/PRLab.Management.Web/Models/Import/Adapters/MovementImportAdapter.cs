using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Models.Import.Adapters;

public sealed class MovementImportAdapter(IManagementMovementsClient client) : IEntityImportAdapter
{
    public EntityType EntityType => EntityType.Movement;

    public async Task<ImportPreview> PreviewAsync(string json, EntityImportMode mode, CancellationToken ct)
    {
        var result = await client.PreviewMovementImportAsync(new MovementImportPreviewDTO { Json = json, Mode = mode }, ct);
        return new ImportPreview(result.Items.Select(item => Map(item, false)).ToArray(), result.Errors.ToArray());
    }

    public async Task<ImportBatch> ExecuteAsync(string json, EntityImportMode mode, IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        var result = await client.ExecuteMovementImportAsync(
            new MovementImportExecuteDTO { Json = json, Mode = mode, SelectedItemIds = ids.ToArray() }, ct);
        return new ImportBatch(result.Committed, result.Items.Select(item => Map(item, result.Committed)).ToArray(), result.Errors.ToArray());
    }

    public void Refresh(IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new MovementImportCommittedAction());
        dispatcher.Dispatch(new LoadMovementAction());
    }

    private static ImportRow Map(MovementImportEntryDTO item, bool committed)
    {
        var values = item.Resolved ?? item.Existing ?? item.Input;
        var name = string.IsNullOrWhiteSpace(values?.Name) ? $"Entry {item.Index + 1}" : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? "—",
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(MovementImportValuesDTO? value) => value is null ? [] :
    [
        new("ID", value.Id?.ToString() ?? "—"),
        new("Name", value.Name ?? "—"),
        new("NameKey", value.NameKey ?? "—"),
        new("Description", value.Description ?? "—"),
        new("Category", value.Category ?? ""),
        new("Aliases", string.Join(", ", value.Aliases ?? [])),
        new("Default work target", value.DefaultWorkTargetType ?? ""),
        new("Allowed work targets", string.Join(", ", value.AllowedWorkTargetTypes ?? [])),
        new("Allowed load targets", string.Join(", ", value.AllowedLoadTargetTypes ?? [])),
        new("Equipment requirements", string.Join(", ", value.EquipmentRequirements ?? [])),
        new("Muscles", string.Join(", ", value.Muscles ?? [])),
        new("Primary pattern", value.PrimaryPattern ?? ""),
        new("Patterns", string.Join(", ", value.Patterns ?? [])),
        new("Technique", value.Technique ?? ""),
        new("Execution positions", string.Join(", ", value.ExecutionPositions ?? [])),
        new("Default execution positions", string.Join(", ", value.DefaultExecutionPositions ?? [])),
        new("Laterality", value.Laterality ?? ""),
        new("Variant of", value.VariantOf ?? ""),
        new("Origin", value.Origin ?? ""),
        new("Owner", value.OwnerUserId?.ToString() ?? ""),
        new("Visibility", value.VisibilityScope ?? ""),
        ..(value.Translations ?? []).Select(translation => new ImportProperty("Description (" + translation.LanguageCode + ")", translation.Content))
    ];
}
