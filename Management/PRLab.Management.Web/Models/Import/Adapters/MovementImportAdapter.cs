using Fluxor;
using PRLab.Management.Web.Common.Localization;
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
        var name = string.IsNullOrWhiteSpace(values?.Name) ? ManagementTexts.Import.EntryName(item.Index + 1) : values.Name;
        return new ImportRow(
            item.ItemId, item.Index, name, values?.NameKey ?? string.Empty, item.EffectiveAction?.ToString() ?? ManagementTexts.Common.MissingValue,
            item.Status, item.Errors?.ToArray() ?? [], item.ChangedFields?.ToArray() ?? [],
            Properties(item.Input), Properties(item.Existing), Properties(item.Resolved), item.SourceJson,
            committed && item.Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged ? item.Resolved?.Id : null) { Warnings = item.Warnings?.ToArray() ?? [] };
    }

    private static IReadOnlyList<ImportProperty> Properties(MovementImportValuesDTO? value) => value is null ? [] :
    [
        new(ManagementTexts.Fields.Id, value.Id?.ToString() ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Name, value.Name ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Import.NameKey, value.NameKey ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Description, value.Description ?? ManagementTexts.Common.MissingValue),
        new(ManagementTexts.Fields.Category, value.Category ?? ""),
        new(ManagementTexts.Fields.Aliases, string.Join(", ", value.Aliases ?? [])),
        new(ManagementTexts.Fields.DefaultWorkTarget, value.DefaultWorkTargetType ?? ""),
        new(ManagementTexts.Fields.AllowedWorkTargets, string.Join(", ", value.AllowedWorkTargetTypes ?? [])),
        new(ManagementTexts.Fields.AllowedLoadTargets, string.Join(", ", value.AllowedLoadTargetTypes ?? [])),
        new(ManagementTexts.Fields.EquipmentRequirements, string.Join(", ", value.EquipmentRequirements ?? [])),
        new(ManagementTexts.Fields.Muscles, string.Join(", ", value.Muscles ?? [])),
        new(ManagementTexts.Fields.PrimaryPattern, value.PrimaryPattern ?? ""),
        new(ManagementTexts.Fields.Patterns, string.Join(", ", value.Patterns ?? [])),
        new(ManagementTexts.Fields.Technique, value.Technique ?? ""),
        new(ManagementTexts.Fields.ExecutionPositions, string.Join(", ", value.ExecutionPositions ?? [])),
        new(ManagementTexts.Fields.DefaultExecutionPositions, string.Join(", ", value.DefaultExecutionPositions ?? [])),
        new(ManagementTexts.Fields.Laterality, value.Laterality ?? ""),
        new(ManagementTexts.Fields.VariantOf, value.VariantOf ?? ""),
        new(ManagementTexts.Fields.Origin, value.Origin ?? ""),
        new(ManagementTexts.Fields.Owner, value.OwnerUserId?.ToString() ?? ""),
        new(ManagementTexts.Fields.Visibility, value.VisibilityScope ?? ""),
        ..(value.Translations ?? []).Select(translation => new ImportProperty(ManagementTexts.Import.TranslatedDescription(translation.LanguageCode), translation.Content))
    ];
}
