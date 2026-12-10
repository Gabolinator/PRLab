using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using static PRLab.Application.WorkoutImport.Model.Validation.WorkoutImportValidationCodes;

namespace PRLab.Application.WorkoutImport.Normalization;

public static class WorkoutImportStructureResolver
{
    public static WorkoutImportDraft Resolve(WorkoutImportDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var blocks = draft.Blocks.ToList();
        foreach (var row in draft.Rows.Where(HasFixedIntervalInformation))
        {
            if (IsAlreadyAssigned(row, blocks) || !HasUniqueSourceIdentity(row, draft.Rows))
            {
                continue;
            }

            if (ResolveIntervalBlock(row) is { } block)
            {
                blocks.Add(block);
            }
        }

        return blocks.Count == draft.Blocks.Count ? draft : draft with { Blocks = blocks };
    }

    internal static bool HasFixedIntervalInformation(WorkoutImportRowDraft row) =>
        row.Steps.Any(step => step.Cadence?.HasFixedIntervalInformation == true);

    internal static (string Code, string Message)? GetIntervalIssue(WorkoutImportRowDraft row) =>
        ValidateIntervalRow(row, out _);

    private static bool IsAlreadyAssigned(
        WorkoutImportRowDraft row,
        IReadOnlyCollection<WorkoutBlockImportDraft> blocks) =>
        blocks.Any(block => block.IsFromRow(row));

    private static bool HasUniqueSourceIdentity(
        WorkoutImportRowDraft row,
        IReadOnlyCollection<WorkoutImportRowDraft> rows) =>
        rows.Count(candidate => candidate.MatchesSource(row.SourceReference, row.Order)) == 1;

    private static WorkoutBlockImportDraft? ResolveIntervalBlock(WorkoutImportRowDraft row)
    {
        if (ValidateIntervalRow(row, out var interval) is not null)
        {
            return null;
        }

        var (step, work, repeatCount, intervalSeconds) = interval;
        var name = string.IsNullOrWhiteSpace(step.ExerciseName) ? "Interval Training" : step.ExerciseName;
        var resolvedStep = step with { Work = work with { SetCount = null }, Cadence = null };
        var segment = new WorkoutSegmentImportDraft
        {
            Name = name,
            WorkMode = WorkMode.Intervals,
            IntervalSeconds = intervalSeconds,
            IntervalScope = IntervalScope.PerBlockRepeat,
            Steps = [resolvedStep]
        };

        return WorkoutBlockImportDraft.CreateFromRow(row, name, [segment], repeatCount);
    }

    private static (string Code, string Message)? ValidateIntervalRow(
        WorkoutImportRowDraft row,
        out (WorkoutStepImportDraft Step, WorkoutWorkImportDraft Work, int RepeatCount, int Seconds) interval)
    {
        interval = default;
        if (row.Steps is not [{ StepKind: WorkoutStepKind.Exercise } step])
        {
            return (UnsupportedIntervalScheduling, "Fixed interval resolution requires a single exercise step.");
        }

        if (step.ExerciseId is not { } id || id == default)
        {
            return (InvalidIntervalScheduling, "Fixed interval resolution requires a valid exercise reference.");
        }

        if (step.Work is not { Value: > 0, SetCount: > 0 and int repeatCount } work)
        {
            return (InvalidIntervalScheduling, "Fixed interval resolution requires a positive work target and set count.");
        }

        if (step.Cadence is not { IntervalSeconds: > 0 and int intervalSeconds } cadence)
        {
            return (InvalidIntervalScheduling, "Fixed interval resolution requires a positive interval duration.");
        }

        if (cadence.Type != WorkoutCadenceType.FixedInterval)
        {
            return (InvalidIntervalScheduling, "Fixed interval cadence has incompatible flags.");
        }

        if (step.Partition is not null ||
            step.Rest is not null ||
            row.WorkWindows.Count > 0 ||
            row.Prescriptions.Any(prescription => prescription.TimeCapSeconds.HasValue) ||
            row.RowSemanticItems.Any(item => item is WorkoutTimeCapSemantic))
        {
            return (UnsupportedIntervalScheduling,
                "Fixed interval resolution does not support additional partition, rest, work window or time cap instructions.");
        }

        if (!row.HasSourceReference)
        {
            return (InvalidIntervalScheduling, "Fixed interval resolution requires a source row reference.");
        }

        interval = (step, work, repeatCount, intervalSeconds);
        return null;
    }
}
