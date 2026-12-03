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
            .Select(NormalizeDraft)
            .ToArray();
    }

    private static WorkoutImportDraft NormalizeDraft(WorkoutImportDraft draft)
    {
        var rows = draft.Rows.Select(NormalizeRow).ToArray();
        var rowsBySource = rows.ToLookup(row => (row.SourceReference, row.Order));
        var blocks =
            draft.Blocks
                .Select(block =>
                {
                    var row = block.SourceRowReference is { } reference
                        ? rowsBySource[(reference, block.Order)].SingleOrDefault()
                        : null;
                    return row is not null && block.Segments.Count == 1
                        ? block with { Segments = [block.Segments[0] with { Steps = row.Steps }] }
                        : block;
                })
                .ToArray();

        return draft with { Rows = rows, Blocks = blocks };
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

        var normalizedRow = row with
        {
            ExerciseInterpretations = exercises,
            RowSemanticItems = RemoveDuplicates(row.RowSemanticItems)
        };

        return normalizedRow.WithResolvedSteps();

        WorkoutImportSemanticItem[] RemoveDuplicates(IReadOnlyList<WorkoutImportSemanticItem> semantics) =>
            semantics
                .Where(item => item is not WorkoutEquipmentSemantic equipment ||
                    equipmentInRow.Add(WorkoutEquipmentOccurrence.From(equipment, separateSettings)))
                .ToArray();
    }
}
