using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Semantic;

namespace PRLab.Application.WorkoutImport.Normalization;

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
        var equipmentInRow = new HashSet<WorkoutEquipmentOccurrence>();
        var rowSemantics =
            row.ExerciseInterpretations
                .SelectMany(exercise => exercise.SemanticItems)
                .Concat(row.RowSemanticItems);
        var separateSettings = WorkoutEquipmentOccurrence.FindSeparateSettingsOrigins(rowSemantics);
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
            semantics
                .Where(item => item is not WorkoutEquipmentSemantic equipment ||
                    equipmentInRow.Add(WorkoutEquipmentOccurrence.From(equipment, separateSettings)))
                .ToArray();
    }
}
