using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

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
        var rowsBySource =
            rows
                .Where(row => row.HasSourceReference)
                .ToLookup(row => (row.SourceReference, row.Order));
        var blocks =
            draft.Blocks
                .Select(block =>
                {
                    if (block.SourceRowReference is not { } reference ||
                        block.Segments is not [var segment] ||
                        segment.WorkMode == WorkMode.Intervals)
                    {
                        return block;
                    }

                    var matchingRows = rowsBySource[(reference, block.Order)].Take(2).ToArray();
                    return matchingRows is [var row]
                        ? block with { Segments = [segment with { Steps = row.Steps }] }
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
