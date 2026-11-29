using PRLab.Domain.Utilities.Interface;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interpretation;
using PRLab.Application.WorkoutImport.Model.Draft;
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
                .Select(entry => CreateWorkoutDraft(entry.Key, source.SourceName, entry.Value))
                .ToList();

        return Task.FromResult(drafts);
    }

    private static WorkoutImportDraft CreateWorkoutDraft(
        DateTime date,
        string? sourceName,
        IReadOnlyList<WorkoutImportRowDraft> rows) =>
        new()
        {
            Date = date,
            SourceReference = sourceName,
            Blocks = WorkoutSemanticResolver.ResolveBlocks(rows),
            Rows = rows,
            Warnings = CollectImportWarnings(rows)
        };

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

    private SortedDictionary<DateTime, List<WorkoutImportRowDraft>> InterpretRowsByDate(
        IEnumerable<ExtractedWorkoutRow> sourceRows,
        ILookup<int, WorkoutImportProperty> columns,
        WorkoutRowInterpreter rowInterpreter,
        CancellationToken ct)
    {
        var rowsByDate = new SortedDictionary<DateTime, List<WorkoutImportRowDraft>>();

        foreach (var row in sourceRows)
        {
            ct.ThrowIfCancellationRequested();

            var rowCells = WorkoutRowCells.CreateForDatedRow(row, columns);
            if (rowCells is null)
            {
                continue;
            }

            var date = rowCells.Date;
            if (!rowsByDate.TryGetValue(date, out var rows))
            {
                rows = [];
                rowsByDate.Add(date, rows);
            }

            var recognizedRow = rowInterpreter.Interpret(rowCells);
            var rowDraft = recognizedRow is null ? null : WorkoutSemanticResolver.ResolveRow(recognizedRow);
            if (rowDraft is not null)
            {
                rows.Add(rowDraft);
            }

            if (logger.Enabled)
            {
                var rowLog = WorkoutRowLog.Format(date, row, rowDraft, rowCells);
                logger.Log(nameof(CoachExcelWorkoutImportInterpreter), rowLog);
            }
        }

        return rowsByDate;
    }
}
