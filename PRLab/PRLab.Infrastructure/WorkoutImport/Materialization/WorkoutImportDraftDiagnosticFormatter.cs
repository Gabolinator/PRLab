using System.Globalization;
using System.Text;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Infrastructure.WorkoutImport.Diagnostics;

namespace PRLab.Infrastructure.WorkoutImport.Materialization;

public static class WorkoutImportDraftDiagnosticFormatter
{
    public static string Format(WorkoutImportDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var date = draft.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var message = new StringBuilder($"Materialization plan · {date}");
        var remainingBlocks = draft.Blocks.ToList();
        var sequence = 0;
        var inUnassignedRows = false;
        foreach (var row in draft.Rows)
        {
            var blocks = remainingBlocks.Where(block => block.IsFromRow(row)).ToArray();
            if (blocks.Length == 0)
            {
                if (!inUnassignedRows)
                {
                    message.AppendLine().AppendLine().Append("Unassigned source rows");
                    inUnassignedRows = true;
                }

                AppendUnassignedRow(message, row);
                continue;
            }

            inUnassignedRows = false;
            foreach (var block in blocks)
            {
                AppendBlock(message, block, draft.Rows.Where(block.IsFromRow).ToArray(), ++sequence);
                remainingBlocks.Remove(block);
            }
        }

        foreach (var block in remainingBlocks)
        {
            AppendBlock(message, block, [], ++sequence);
        }

        if (draft.Rows.Count == 0 && draft.Blocks.Count == 0)
        {
            AppendLine(message, string.Empty, "Block grouping: UNRESOLVED (no block drafts or source rows)");
        }

        return message.ToString();
    }

    private static void AppendBlock(
        StringBuilder message,
        WorkoutBlockImportDraft block,
        IReadOnlyList<WorkoutImportRowDraft> sourceRows,
        int sequence)
    {
        message.AppendLine();
        var structure = block.Segments.Any(segment => segment.WorkMode == WorkMode.Intervals)
            ? "interval block draft" : "existing draft";
        AppendLine(message, string.Empty, $"Block candidate #{sequence} · {structure} · {block.Name}");
        var source = sourceRows.Count switch
        {
            0 => "UNRESOLVED",
            1 => DescribeRowReference(sourceRows[0]),
            _ => $"AMBIGUOUS · {string.Join(", ", sourceRows.Select(DescribeRowReference))}"
        };
        AppendLine(message, "  ", $"Source row: {source}");
        AppendLine(message, "  ", $"Block type: {block.BlockType?.ToString() ?? "UNRESOLVED"}");
        if (block.Intensity is { } intensity)
        {
            AppendLine(message, "  ", $"Intensity: {intensity}");
        }

        if (block.RepeatCount > 1 || block.RestBetweenRepeatsSeconds.HasValue)
        {
            var rest = block.RestBetweenRepeatsSeconds is { } seconds ? $" · {seconds} s rest between repeats" : string.Empty;
            AppendLine(message, "  ", $"Block repeat prescription: {block.RepeatCount}{rest}");
        }

        AppendLine(message, "  ", $"Draft segment count: {block.Segments.Count}");
        for (var index = 0; index < block.Segments.Count; index++)
        {
            AppendSegment(message, block.Segments[index], index + 1);
        }
    }

    private static void AppendSegment(StringBuilder message, WorkoutSegmentImportDraft segment, int sequence)
    {
        AppendLine(message, "  ", $"Segment #{sequence} · {segment.Name}");
        if (segment.DraftIntensity is { } intensity)
        {
            AppendLine(message, "    ", $"Intensity: {FormatIntensity(intensity)}");
        }

        if (segment.WorkMode is { } mode)
        {
            AppendLine(message, "    ", $"Work mode: {WorkoutImportSemanticLog.FormatWorkMode(mode)}");
        }

        if (segment.WorkWindowSeconds is { } window)
        {
            AppendLine(message, "    ", $"Work window: {FormatDuration(window)}");
        }

        if (segment.TimeCapSeconds is { } cap)
        {
            AppendLine(message, "    ", $"Time cap: {FormatDuration(cap)}");
        }

        if (segment.IntervalSeconds is { } interval)
        {
            var scope = segment.IntervalScope is { } configuredScope ? configuredScope.ToString() : "UNRESOLVED";
            AppendLine(message, "    ", $"Segment interval: Every {interval} s · Scope: {scope}");
        }

        if (segment.WorkMode == WorkMode.Intervals)
        {
            AppendLine(message, "    ", $"Score type: {segment.ScoreType ?? WorkoutScoreType.Completed}");
        }

        if (segment.RestAfterSegmentSeconds is { } rest)
        {
            AppendLine(message, "    ", $"Rest after segment: {FormatDuration(rest)}");
        }

        AppendLine(message, "    ", $"Draft step count: {segment.Steps.Count}");
        for (var index = 0; index < segment.Steps.Count; index++)
        {
            var step = segment.Steps[index];
            AppendLine(message, "    ", $"Step #{index + 1} · {DescribeStep(step)}");
            AppendStepDecisions(message, step, "      ");
        }

        var repeatedSources =
            segment.Steps
                .Where(step => step.ExerciseId.HasValue && step.Work is not null && step.Load is not null)
                .GroupBy(step => (step.ExerciseId, step.SourceText))
                .Where(group => group.Select(step => step.Load).Distinct().Skip(1).Any());
        foreach (var series in repeatedSources)
        {
            AppendLine(message, "    ", $"{series.First().ExerciseName ?? "Exercise"} load series: {series.Count()} draft steps");
        }
    }

    private static void AppendUnassignedRow(StringBuilder message, WorkoutImportRowDraft row)
    {
        AppendLine(message, "  ", $"Source row: {DescribeRowReference(row)}");
        AppendLine(message, "    ", "Block grouping: UNRESOLVED");
        AppendLine(message, "    ", "Segment structure: UNRESOLVED");
        if (row.WorkWindows.Count > 0)
        {
            var windows =
                row.WorkWindows.Select(window => $"{WorkoutImportSemanticLog.FormatWorkMode(window.Mode)} {FormatDuration(window.DurationSeconds)}");
            AppendLine(message, "    ", $"Work windows: {string.Join(", ", windows)} · Segment mapping: UNRESOLVED");
        }

        if (row.Steps.Count > 0)
        {
            for (var index = 0; index < row.Steps.Count; index++)
            {
                var step = row.Steps[index];
                AppendLine(message, "    ", $"Step #{index + 1} · {DescribeStep(step)}");
                AppendStepDecisions(message, step, "      ");
            }

            return;
        }

        var exercisePrescriptions = row.Prescriptions.ToLookup(prescription => (
            Id: prescription.ExerciseId ?? prescription.Step.ExerciseId,
            Reference: prescription.ExerciseSourceReference,
            Offset: prescription.ExerciseSourceOffset));
        foreach (var group in exercisePrescriptions)
        {
            if (group.Key.Id.HasValue)
            {
                AppendExerciseCandidate(message, group.Select(prescription => prescription.Step).ToList());
                continue;
            }

            foreach (var prescription in group)
            {
                AppendLine(message, "    ", $"Step candidate: {DescribeStep(prescription.Step)}");
                AppendStepDecisions(message, prescription.Step, "      ");
                if (prescription.TimeCapSeconds is { } cap)
                {
                    AppendLine(message, "      ", $"Time cap: {FormatDuration(cap)} · Placement: UNRESOLVED");
                }
            }
        }

        foreach (var exercise in row.ExerciseInterpretations)
        {
            if (!exercisePrescriptions.Contains((exercise.Exercise.Id, exercise.Source.Reference, exercise.Source.Offset)))
            {
                AppendLine(message, "    ", $"Exercise candidate: {exercise.Exercise.Name} · Step prescription: UNRESOLVED");
            }
        }
    }

    private static void AppendExerciseCandidate(StringBuilder message, IReadOnlyList<WorkoutStepImportDraft> steps)
    {
        var name = steps.Select(step => step.ExerciseName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name)) ?? "Exercise";
        var loadedWork = steps.Where(step => step is { Work: not null, Load: not null }).ToList();
        if (loadedWork.Count > 1 && loadedWork.Select(step => step.Load).Distinct().Skip(1).Any())
        {
            var loads = loadedWork.Select(step => WorkoutImportSemanticLog.FormatLoad(step.Load!));
            AppendLine(message, "    ", $"Exercise candidate: {name}");
            AppendLine(message, "      ", $"Ordered load progression ({loadedWork.Count} entries): {string.Join(" → ", loads)}");
            AppendLine(message, "      ", "Step count and progression strategy: UNRESOLVED");
            foreach (var step in steps)
            {
                AppendStepDecisions(message, step, "      ");
            }

            return;
        }

        var work = steps.Where(step => step.Work is not null).ToList();
        var load = steps.Where(step => step.Load is not null).ToList();
        var rate = steps.Select(step => step.Rate).OfType<WorkoutRateImportDraft>().Distinct().ToList();
        if (work.Count == 1 && load.Count <= 1)
        {
            var prescription = DescribePrescription(work[0].Work, load.FirstOrDefault()?.Load, rate.Count == 1 ? rate[0] : null);
            AppendLine(message, "    ", $"Exercise step candidate: {name} · {prescription}");
        }
        else
        {
            AppendLine(message, "    ", $"Exercise candidate: {name} · Step count and prescription: UNRESOLVED");
        }

        foreach (var step in steps)
        {
            AppendStepDecisions(message, step, "      ");
        }
    }

    private static void AppendStepDecisions(StringBuilder message, WorkoutStepImportDraft step, string indent)
    {
        if (step.Partition is { } partition)
        {
            var repeats = partition.RepeatCount is { } count ? $"{count} repeats" : null;
            var rest = partition.RestBetweenRepeats is { } between
                ? FormatPlacedRest("Rest between partitions", between)
                : null;
            AppendLine(message, indent, JoinDetails($"Work partition: {partition.Strategy}", repeats, rest));
            for (var index = 0; index < partition.RepeatDetails.Count; index++)
            {
                var repeat = partition.RepeatDetails[index];
                var repeatRest = repeat.RestAfterRepeat is { } afterRepeat ? FormatPlacedRest("Rest after repeat", afterRepeat) : null;
                AppendLine(message, indent, JoinDetails(
                    $"Repeat #{index + 1}",
                    DescribePrescription(repeat.Work, repeat.Load, repeat.Rate),
                    repeatRest,
                    repeat.Notes));
            }
        }

        if (step.Work?.SetCount is > 1 and var sets)
        {
            AppendLine(message, indent, $"Repeat strategy: UNRESOLVED · {sets} sets detected");
        }

        if (step.Cadence is { } cadence)
        {
            var interval = cadence.IntervalSeconds is { } seconds ? $"Every {seconds} s" : null;
            if (cadence.HasFixedIntervalInformation)
            {
                AppendLine(message, indent, JoinDetails("Cadence placement: UNRESOLVED", interval));
            }

            if (cadence.Type.HasFlag(WorkoutCadenceType.SelfPaced))
            {
                AppendLine(message, indent, "Timing: Self-paced");
            }
        }

        if (step.StepKind == WorkoutStepKind.Exercise && step.Rest is { } afterStep)
        {
            AppendLine(message, indent, FormatPlacedRest("Rest after step", afterStep));
        }

        if (step.Execution?.Pause is { } pause)
        {
            AppendLine(message, indent, $"Execution: {WorkoutImportSemanticLog.FormatPause(pause)}");
        }

        if (step.Execution?.Hold is { } hold)
        {
            AppendLine(message, indent, WorkoutImportSemanticLog.FormatHold(hold));
        }

        foreach (var cue in step.Execution?.Cues ?? [])
        {
            AppendLine(message, indent, $"{cue.Origin.Source.Text} · {WorkoutImportSemanticLog.DescribeSemanticItem(cue)}");
        }

        foreach (var requirement in step.AssistanceRequirements)
        {
            AppendLine(message, indent, JoinDetails(
                $"Assistance: {requirement.Mechanism}",
                requirement.Effect.ToString(),
                requirement.ContactSource?.Text ?? requirement.SupportEquipment?.Name,
                requirement.AssociationIssue));
        }

        foreach (var equipment in step.EquipmentConfigurations)
        {
            var quantity = equipment.Quantity is { } count ? $"quantity {count}" : null;
            var height = equipment.Height is { } measurement
                ? FormattableString.Invariant($"height {measurement} {equipment.HeightUnit}")
                : null;
            AppendLine(message, indent, JoinDetails(
                $"Equipment draft: {equipment.Name}", quantity, height, equipment.Relation?.ToString(), equipment.AssociationIssue));
        }

        foreach (var attribute in step.Attributes)
        {
            var label = attribute.Type switch
            {
                WorkoutImportAttributeType.MovementQuality => "Movement quality",
                WorkoutImportAttributeType.EquipmentQuantity => "Equipment quantity",
                WorkoutImportAttributeType.EquipmentRelation => "Equipment configuration",
                WorkoutImportAttributeType.EquipmentHeight => "Equipment height",
                WorkoutImportAttributeType.EquipmentUnit => "Equipment unit",
                _ => attribute.Type.ToString()
            };
            AppendLine(message, indent, $"{label}: {attribute.Value}");
        }

        if (!string.IsNullOrWhiteSpace(step.Notes))
        {
            AppendLine(message, indent, $"Notes: {step.Notes}");
        }
    }

    private static string FormatPlacedRest(string label, WorkoutRestImportDraft rest) =>
        WorkoutImportSemanticLog.FormatRest(rest, label);

    private static string DescribeStep(WorkoutStepImportDraft step)
    {
        var exercise = step.StepKind == WorkoutStepKind.Exercise ? step.ExerciseName ?? "Exercise identity: UNRESOLVED" : null;
        var rest = step.StepKind == WorkoutStepKind.Rest && step.Rest is { } target
            ? WorkoutImportSemanticLog.FormatRest(target)
            : null;
        return JoinDetails(step.StepKind.ToString(), exercise, DescribePrescription(step.Work, step.Load, step.Rate), rest);
    }

    private static string DescribePrescription(WorkoutWorkImportDraft? work, WorkoutLoadImportDraft? load, WorkoutRateImportDraft? rate)
    {
        var workText = work is null ? null : WorkoutImportSemanticLog.FormatWork(work with { SetCount = null });
        var loadText = load is null ? null : WorkoutImportSemanticLog.FormatLoad(load);
        var workAndLoad = string.Join(" @ ", new[] { workText, loadText }.OfType<string>());
        var rateText = rate switch
        {
            null => null,
            { Metric: WorkoutRateMetric.Calories, Period: WorkoutRatePeriod.Hour, Value: > 0 }
                => $"Intensity: {FormatIntensity(rate.ToTargetIntensity())}",
            _ => $"Rate: {WorkoutImportSemanticLog.FormatRate(rate)} · Intensity mapping: UNRESOLVED"
        };

        return JoinDetails(workAndLoad, rateText);
    }

    private static string FormatIntensity(TargetIntensity intensity)
    {
        if (intensity.Level is { } level)
        {
            return level.ToString();
        }

        var target = intensity.Value?.ToString(CultureInfo.InvariantCulture)
            ?? (intensity.Range is { } range
                ? FormattableString.Invariant($"{range.MinValue}–{range.MaxValue}")
                : $"{intensity.PaceTarget?.Duration:c} {intensity.PaceTarget?.Unit}");

        var unit = intensity.Type == IntensityMeasureType.CaloriesPerHour
            ? "cal/h"
            : intensity.Type.ToString();
        return $"{target} {unit}";
    }

    private static string DescribeRowReference(WorkoutImportRowDraft row)
    {
        var order = row.Order is { } value ? $"#{value}" : null;
        var reference = JoinDetails(order, row.SourceReference);
        return reference.Length == 0 ? "unavailable" : reference;
    }

    private static string FormatDuration(int seconds) =>
        seconds >= 60 && seconds % 60 == 0 ? $"{seconds / 60} min" : $"{seconds} s";

    private static string JoinDetails(params string?[] parts) =>
        string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));

    private static void AppendLine(StringBuilder message, string indent, string text) =>
        message.AppendLine().Append(indent).Append(text.ReplaceLineEndings(" "));
}
