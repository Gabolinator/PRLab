using PRLab.Application.Models.ImportDraft;
using PRLab.Application.WorkoutImport.Model;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport;

public sealed class WorkoutImportDraftNormalizer : IWorkoutImportDraftNormalizer
{
    public IReadOnlyList<WorkoutImportDraft> Normalize(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context)
    {
        ArgumentNullException.ThrowIfNull(drafts);
        ArgumentNullException.ThrowIfNull(context);

        return drafts
            .Select(draft => draft with { Rows = draft.Rows.Select(NormalizeRow).ToArray() })
            .ToArray();
    }

    private static WorkoutImportRowDraft NormalizeRow(WorkoutImportRowDraft row)
    {
        var equipmentInRow = new HashSet<(
            WorkoutSemanticOrigin Origin, EquipmentId Id, int? Quantity, WorkoutEquipmentRelation? Relation,
            decimal? Height, WorkTargetType? WorkHint)>();
        var exercises =
            row.ExerciseInterpretations
                .Select(exercise => exercise with { SemanticItems = RemoveDuplicates(exercise.SemanticItems) })
                .ToArray();

        return row with
        {
            ExerciseInterpretations = exercises,
            RowSemanticItems = RemoveDuplicates(row.RowSemanticItems)
        };

        WorkoutImportSemanticItem[] RemoveDuplicates(IReadOnlyList<WorkoutImportSemanticItem> semantics) =>
            semantics.Where(item =>
                item is not WorkoutEquipmentSemantic { EquipmentId: { } id } equipment ||
                equipmentInRow.Add((
                    equipment.Origin,
                    id,
                    equipment.Quantity,
                    equipment.Relation,
                    equipment.HeightCentimeters,
                    equipment.WorkTargetHint)))
                .ToArray();
    }
}
