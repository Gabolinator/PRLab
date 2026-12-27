using System.Globalization;
using System.Text;
using PRLab.Common.Utilities;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interpretation;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel.Extensions;
using PRLab.Infrastructure.WorkoutImport.Profile.Excel;

namespace PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;

public sealed class CoachExcelWorkoutImportInterpreter(
    IAppLogger logger)
    : WorkoutImportInterpreter<ExtractedExcelWorkoutSource>
{
    public override Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
        ExtractedExcelWorkoutSource source,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var profile = context.Profile;
        var excelProfile = profile.GetRequiredSourceProfile<ExcelWorkoutImportSourceProfile>();
        var columns = excelProfile.GetCoachColumnMapping();

        var rowInterpreter = new WorkoutRowInterpreter(context, logger);
        var sourceRows = source.Sheets.SelectMany(sheet => sheet.Rows);
        var rowsByDate = InterpretRowsByDate(sourceRows, columns, rowInterpreter, ct);

        logger.Log(
            nameof(CoachExcelWorkoutImportInterpreter),
            $"Found {rowsByDate.Count} distinct workout dates.");

        IReadOnlyList<WorkoutImportDraft> drafts =
            rowsByDate
                .Select(entry => CreateWorkoutDraft(
                    entry.Key, source.SourceName, entry.Value.Rows, entry.Value.Prescription))
                .ToList();

        return Task.FromResult(drafts);
    }

    private static WorkoutImportDraft CreateWorkoutDraft(
        DateTime date,
        string? sourceName,
        IReadOnlyList<WorkoutImportRowDraft> rows,
        StringBuilder prescription) =>
        new()
        {
            Date = date,
            Description = CollectCircuitNotes(rows),
            SourceReference = sourceName,
            SourceItemIdentifier = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            SourceItemDate = DateOnly.FromDateTime(date),
            ContentFingerprint = ContentFingerprintCalculator.Calculate(prescription.ToString()),
            Blocks = WorkoutSemanticResolver.ResolveBlocks(rows),
            Rows = rows,
            Warnings = CollectImportWarnings(rows)
        };

    private static string? CollectCircuitNotes(IReadOnlyList<WorkoutImportRowDraft> rows)
    {
        var notes = rows
            .Where(row => row.StandaloneBlockHeading is not null || row.RowSemanticItems.OfType<WorkoutCircuitRepeatSemantic>().Any())
            .SelectMany(row => row.UnconsumedText
                .Where(fragment => fragment.Text.Any(char.IsLetterOrDigit))
                .Select(fragment => $"{row.StandaloneBlockHeading ?? row.SourceText} ({fragment.SourceReference}): {fragment.Text.Trim()}"))
            .ToList();

        return notes.Count == 0 ? null : string.Join(Environment.NewLine, notes);
    }

    private static IReadOnlyList<WorkoutImportWarning> CollectImportWarnings(
        IReadOnlyList<WorkoutImportRowDraft> rows)
    {
        var exerciseWarnings =
            rows
                .SelectMany(row => row.ExerciseParts
                    .Where(part => part.Warning is not null)
                    .Select(part => new WorkoutImportWarning
                    {
                        Severity = WorkoutImportIssueSeverity.Warning,
                        Message = $"{row.SourceReference}: {part.Warning}"
                    }));

        var ambiguousBlockRows = rows.Where(row => row.WorkWindows.Count > 1);
        var blockWarnings = ambiguousBlockRows.Select(row => new WorkoutImportWarning
        {
            Severity = WorkoutImportIssueSeverity.Warning,
            Message = $"{row.SourceReference}: Multiple work windows were found in one row. Exercise grouping needs review."
        });
        var prescriptionWarnings = rows.SelectMany(row => row.Warnings);

        return exerciseWarnings
            .Concat(prescriptionWarnings)
            .Concat(blockWarnings)
            .ToList();
    }

    private SortedDictionary<DateTime, (List<WorkoutImportRowDraft> Rows, StringBuilder Prescription)> InterpretRowsByDate(
        IEnumerable<ExtractedWorkoutRow> sourceRows,
        ILookup<int, WorkoutImportProperty> columns,
        WorkoutRowInterpreter rowInterpreter,
        CancellationToken ct)
    {
        var rowsByDate = new SortedDictionary<DateTime, (List<WorkoutImportRowDraft> Rows, StringBuilder Prescription)>();

        foreach (var row in sourceRows)
        {
            ct.ThrowIfCancellationRequested();

            var rowCells = WorkoutRowCells.CreateForDatedRow(row, columns);
            if (rowCells is null)
            {
                continue;
            }

            var date = rowCells.Date;
            if (!rowsByDate.TryGetValue(date, out var workout))
            {
                workout = ([], new StringBuilder());
                rowsByDate.Add(date, workout);
            }

            AppendPrescription(workout.Prescription, rowCells);

            var recognizedRow = rowInterpreter.Interpret(rowCells);
            var rowDraft = recognizedRow is null ? null : WorkoutSemanticResolver.ResolveRow(recognizedRow);
            if (rowDraft is not null)
            {
                workout.Rows.Add(rowDraft);
            }

            if (logger.Enabled)
            {
                var rowLog = WorkoutRowLog.Format(date, row, rowDraft, rowCells);
                logger.Log(nameof(CoachExcelWorkoutImportInterpreter), rowLog);
            }
        }

        return rowsByDate;
    }

    private static void AppendPrescription(StringBuilder prescription, WorkoutRowCells row)
    {
        var exercise = NormalizePrescriptionText(row.GetExpectedCell(WorkoutImportProperty.Exercise));
        var details = NormalizePrescriptionText(row.GetExpectedCell(WorkoutImportProperty.Details));
        if (exercise.Length == 0 && details.Length == 0)
        {
            return;
        }

        // The profile's notes column can contain recorded results. Lengths delimit
        // the two prescription fields even when either contains punctuation or newlines.
        prescription.Append(CultureInfo.InvariantCulture, $"{exercise.Length}:{exercise}{details.Length}:{details}");
    }

    private static string NormalizePrescriptionText(WorkoutRowCell? cell) =>
        cell?.Text.ReplaceLineEndings("\n").Trim().Normalize() ?? string.Empty;
}
