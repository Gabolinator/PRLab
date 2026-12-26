using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Import;

public sealed record EquipmentImportSnapshot(
    EquipmentImportJsonDto Equipment,
    IReadOnlyList<DescriptionTranslationImportJsonDto> Translations);

/// <summary>
/// The item identifier is bound to the original JSON content and zero-based array position.
/// For a create preview, resolved entity IDs are provisional until execution commits.
/// </summary>
public sealed record EquipmentImportItem(
    string ItemId,
    int Index,
    string SourceJson,
    EquipmentImportJsonDto? Input,
    ImportOperation? EffectiveAction,
    EntityImportStatus Status,
    EquipmentImportSnapshot? Existing,
    EquipmentImportSnapshot? Resolved,
    IReadOnlyList<string> ChangedFields,
    IReadOnlyList<string> Errors)
{
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record EquipmentImportPreview(
    IReadOnlyList<EquipmentImportItem> Items,
    IReadOnlyList<string> Errors);

/// <summary>Committed indicates a confirmed successful transaction. An unknown commit outcome is reported per item.</summary>
public sealed record EquipmentImportExecutionResult(
    bool Committed,
    IReadOnlyList<EquipmentImportItem> Items,
    IReadOnlyList<string> Errors);
