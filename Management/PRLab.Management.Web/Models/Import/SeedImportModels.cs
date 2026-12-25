using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Import;

public sealed record SeedImportFile(string Name, string Json);

public sealed record ImportProperty(string Name, string Value);

public sealed record ImportRow(
    string ItemId, int Index, string Name, string NameKey, string EffectiveAction,
    ImportItemStatus Status, IReadOnlyList<string> Errors, IReadOnlyList<string> ChangedFields,
    IReadOnlyList<ImportProperty> Input, IReadOnlyList<ImportProperty> Existing,
    IReadOnlyList<ImportProperty> Resolved, string SourceJson, Guid? PersistedId)
{
    public bool CanSelect => Status is ImportItemStatus.Create or ImportItemStatus.Update or ImportItemStatus.Unchanged;
}

public sealed record ImportPreview(IReadOnlyList<ImportRow> Items, IReadOnlyList<string> Errors);
public sealed record ImportBatch(bool Committed, IReadOnlyList<ImportRow> Items, IReadOnlyList<string> Errors)
{
    public IReadOnlyList<Guid> ExportableIds => Committed
        ? Items.Where(item => item.CanSelect && item.PersistedId.HasValue)
            .Select(item => item.PersistedId!.Value).Distinct().ToArray()
        : [];
}
