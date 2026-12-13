using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

internal readonly record struct WorkoutEquipmentOccurrence(
    EquipmentId? EquipmentId,
    string? UnresolvedName,
    WorkoutSemanticTarget Target,
    string? SourceReference,
    int? SourceColumn,
    int SourceOffset,
    int SourceLength,
    int? SeriesIndex,
    int? Quantity,
    WorkoutEquipmentRelation? Relation,
    decimal? HeightCentimeters,
    WorkTargetType? WorkTargetHint,
    WorkoutSemanticOrigin? SeparateSettingsOrigin)
{
    public static HashSet<WorkoutSemanticOrigin> FindSeparateSettingsOrigins(IEnumerable<WorkoutImportSemanticItem> semantics) =>
        semantics
            .Where(item => item is WorkoutEquipmentQuantitySemantic or WorkoutEquipmentHeightSemantic or WorkoutEquipmentUnitSemantic)
            .Select(item => item.Origin)
            .ToHashSet();

    public static WorkoutEquipmentOccurrence From(
        WorkoutEquipmentSemantic equipment,
        IReadOnlySet<WorkoutSemanticOrigin> separateSettingsOrigins)
    {
        var origin = equipment.Origin;
        var source = origin.Source;

        return new WorkoutEquipmentOccurrence(
            equipment.EquipmentId,
            equipment.EquipmentId.HasValue ? null : equipment.Name,
            origin.Target,
            source.Reference,
            source.Reference is null ? source.ColumnIndex : null,
            source.Offset,
            source.Length,
            origin.SeriesIndex,
            equipment.Quantity,
            equipment.Relation,
            equipment.HeightCentimeters,
            equipment.WorkTargetHint,
            separateSettingsOrigins.Contains(origin) ? origin : null);
    }
}
