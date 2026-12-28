using System.Globalization;
using System.Text.RegularExpressions;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Formatters.Shared;

internal sealed partial class WorkoutTextRenderer
{
    private static readonly Regex wordBoundary = new("(?<=[a-z])(?=[A-Z])", RegexOptions.CultureInvariant);

    private static void AppendPrescription(WorkoutTextWriter text, WorkoutStepPrescription prescription, WorkoutStepPresentation step)
    {
        var exercise = step.Exercise;
        var work = FormatWork(prescription.WorkTarget);
        var load = FormatLoad(prescription.LoadTarget, step.LoadReferenceNames);
        var combineRepeatedWork = text.IsMarkdown && work is not null && prescription.Partition is
            { Strategy: WorkPartitionStrategy.Repeated, RepeatCount: > 1, RepeatDetails.Count: 0 };
        if (work is not null)
        {
            var primary = load is null ? work : $"{work} @ {load}";
            if (combineRepeatedWork)
                primary = $"{prescription.Partition!.RepeatCount} sets × {primary}";
            text.Emphasized(3, primary);
        }
        else if (text.IsMarkdown && load is not null)
        {
            text.Emphasized(3, $"Load: {load}");
        }
        else
        {
            AppendDetail(text, 3, "Load", load);
        }

        if (exercise?.Steps.Count != 1)
        {
            AppendLine(text, 3, FormatSideExecution(prescription.SideExecution));
        }
        AppendIntent(text, 3, prescription.IntentOverride);
        foreach (var target in step.Measurements
            .Where(item => item.Scope == MeasurementTargetScope.Exercise))
            AppendDetail(text, 3, "Target", MeasurementTargetText.Format(target.Target));
        if (exercise is null)
        {
            foreach (var target in step.Measurements.Where(item => item.Scope == MeasurementTargetScope.Movement))
                AppendDetail(text, 3, "Unresolved movement target", MeasurementTargetText.Format(target.Target));
        }
        if (step.MeasurementResolutionFailed)
        {
            foreach (var item in prescription.MeasurementOverrides.Where(item => item.Target is not null))
                AppendDetail(text, 3, "Recorded unresolved target" + MeasurementScope(item.ExerciseStepId, exercise), MeasurementTargetText.Format(item.Target!));
        }
        foreach (var suppression in prescription.MeasurementOverrides.Where(item => item.Target is null))
            AppendLine(text, 3, $"Suppress {suppression.Type} ({suppression.Aggregation}){MeasurementScope(suppression.ExerciseStepId, exercise)}.");
        AppendTimeConstraint(text, 3, prescription.TimeConstraint);
        AppendDetail(text, 3, "Estimated duration", FormatEstimate(prescription.EstimatedStepDuration));
        AppendPartition(text, prescription, step, combineRepeatedWork);
        AppendDetail(text, 3, "Rest after this step", FormatRest(prescription.RestAfterStep));
    }

    private static string? FormatSideExecution(LateralityExecution? sideExecution) => sideExecution switch
        {
            null or LateralityExecution.NotApplicable => null,
            LateralityExecution.Alternating => "Alternate sides.",
            LateralityExecution.LeftThenRight => "Complete the left side, then the right.",
            LateralityExecution.RightThenLeft => "Complete the right side, then the left.",
            LateralityExecution.WeakSideFirst => "Start on the weaker side.",
            LateralityExecution.LeftOnly => "Use the left side only.",
            LateralityExecution.RightOnly => "Use the right side only.",
            _ => "Side order unsupported."
        };

    private static void AppendPartition(WorkoutTextWriter text, WorkoutStepPrescription step, WorkoutStepPresentation presentation,
        bool combinedRepeatedWork)
    {
        var exercise = presentation.Exercise;
        var partition = step.Partition;
        if (partition is null)
        {
            return;
        }

        if (!combinedRepeatedWork)
        {
            var count = partition.RepeatCount is { } repeats
                ? $"{repeats} {(text.IsMarkdown && repeats == 1 ? "set" : "sets")}"
                : "set count unspecified";
            text.Detail(3, "Partition", partition.Strategy switch
            {
                WorkPartitionStrategy.Repeated => $"Repeat the prescribed work · {count}.",
                WorkPartitionStrategy.SplitAnyhow => "Split the work into sets as needed.",
                WorkPartitionStrategy.VariableRepeats => text.IsMarkdown && partition.RepeatCount == 1
                    ? $"Follow the set below · {count}." : $"Follow the sets below · {count}.",
                WorkPartitionStrategy.Unbroken => "Complete the work unbroken.",
                _ => "Work partition strategy unsupported."
            }, includePlainTextLabel: false);
        }
        AppendDetail(text, 4, "Rest between sets", FormatRest(partition.RestBetweenRepeats));

        foreach (var repeat in partition.RepeatDetails.OrderBy(repeat => repeat.Sequence))
        {
            var work = FormatWork(repeat.WorkTarget);
            var load = FormatLoad(repeat.LoadTarget, presentation.LoadReferenceNames);
            var prescription = work is not null && load is not null ? $"{work} @ {load}" : work ?? load;
            text.Group(4, JoinDetails($"Set {repeat.Sequence}", prescription));
            foreach (var target in presentation.RepeatMeasurements[repeat.Sequence]
                .Where(target => target.Scope == MeasurementTargetScope.WorkRepeat))
                AppendDetail(text, 5, "Target" + MeasurementScope(target.ExerciseStepId, exercise), MeasurementTargetText.Format(target.Target));
            if (presentation.MeasurementResolutionFailed)
            {
                foreach (var item in repeat.MeasurementOverrides.Where(item => item.Target is not null))
                    AppendDetail(text, 5, "Recorded unresolved target" + MeasurementScope(item.ExerciseStepId, exercise), MeasurementTargetText.Format(item.Target!));
            }
            foreach (var suppression in repeat.MeasurementOverrides.Where(item => item.Target is null))
                AppendLine(text, 5, $"Suppress {suppression.Type} ({suppression.Aggregation}){MeasurementScope(suppression.ExerciseStepId, exercise)} for this repeat.");
            AppendDetail(text, 5, "Rest after set", FormatRest(repeat.RestAfterRepeat));
            text.Note(5, "Note", repeat.Notes);
        }
    }

    private static string MeasurementScope(ExerciseStepsId? stepId, ExercisePresentation? exercise)
    {
        if (stepId is null) return string.Empty;
        var step = exercise?.Steps.FirstOrDefault(item => item.Id == stepId.Value);
        return step is null ? " (unresolved movement step)" : $" (movement {step.Sequence})";
    }
    private static string? FormatWork(WorkTarget? target)
    {
        if (target is null)
        {
            return null;
        }

        var quantity = Number(target.Value);
        var work = target.TargetType switch
        {
            WorkTargetType.Repetitions => $"{quantity} {(target.Value == 1 ? "rep" : "reps")}",
            WorkTargetType.DurationSeconds => FormatSeconds(target.Value),
            WorkTargetType.DistanceMeters => $"{quantity} m",
            WorkTargetType.Calories => $"{quantity} cal",
            WorkTargetType.TimeUnderTensionSeconds => $"{FormatSeconds(target.Value)} under tension",
            _ => $"{quantity} (work unit unsupported)"
        };

        return work + (target.Scope switch
        {
            WorkTargetScope.Total => string.Empty,
            WorkTargetScope.PerSide => " per side",
            WorkTargetScope.Left => " on the left",
            WorkTargetScope.Right => " on the right",
            _ => " (work scope unsupported)"
        });
    }

    private static string? FormatLoad(LoadTarget? target, IReadOnlyDictionary<LoadReference, string> referenceNames)
    {
        if (target is null)
        {
            return null;
        }

        if (target.Type == LoadTargetType.None) return null;

        if (target.Type == LoadTargetType.BodyWeight)
        {
            return "bodyweight";
        }

        if (target.Value is not { } value)
        {
            return "load value unavailable";
        }

        var quantity = Number(value);
        var units = target.Unit switch
        {
            LoadUnit.Kilogram => $"{quantity} kg",
            LoadUnit.Pound => $"{quantity} lb",
            LoadUnit.Percent => $"{quantity}%",
            LoadUnit.Level => $"level {quantity}",
            LoadUnit.RM => $"{quantity}RM",
            _ => $"{quantity} (load unit unavailable)"
        };

        var load = target.Type switch
        {
            LoadTargetType.ExternalLoad => units,
            LoadTargetType.AddedBodyWeightLoad => $"bodyweight + {units}",
            LoadTargetType.AssistedBodyWeight => $"bodyweight with {units} assistance",
            LoadTargetType.RepMax when target.Unit == LoadUnit.Percent => target.ReferenceRepMax is { } reps
                ? $"{units} of {reps}RM"
                : $"{units} of rep max (rep count unavailable)",
            LoadTargetType.RepMax => units,
            LoadTargetType.ResistanceBand => $"resistance band {units}",
            LoadTargetType.MachineSetting => $"machine setting {units}",
            LoadTargetType.PercentageOfOneRepMax => $"{units} of 1RM",
            LoadTargetType.RateOfPerceivedExertion => $"RPE {quantity}",
            LoadTargetType.RepsInReserve => $"{quantity} RIR",
            _ => $"{units} (load type unsupported)"
        };

        return target.LoadReference is { } reference
            ? $"{load} for {referenceNames.GetValueOrDefault(reference) ?? "a reference whose name is unavailable"}" : load;
    }

    private static string? FormatRest(RestTarget? rest) =>
        rest?.Policy switch
        {
            null => null,
            RestPolicy.None => "none",
            RestPolicy.Fixed => FormatRestDuration(rest.Seconds),
            RestPolicy.NoMoreThan => $"up to {FormatRestDuration(rest.Seconds ?? rest.MaximumSeconds)}",
            RestPolicy.AtLeast => $"at least {FormatRestDuration(rest.Seconds ?? rest.MinimumSeconds)}",
            RestPolicy.Range => $"{FormatRestDuration(rest.MinimumSeconds)} to {FormatRestDuration(rest.MaximumSeconds)}",
            RestPolicy.AsNeeded => "as needed",
            RestPolicy.UntilRecovered => "until recovered",
            _ => "rest policy unsupported"
        };

    private static string FormatRestDuration(int? seconds) =>
        seconds.HasValue ? FormatSeconds(seconds.Value) : "duration unavailable";

    private static void AppendTimeConstraint(WorkoutTextWriter text, int indent, TimeConstraint? constraint)
    {
        if (constraint is null)
        {
            return;
        }

        var duration = constraint.Duration is { } value ? FormatDuration(value) : "duration unavailable";
        switch (constraint.Kind)
        {
            case TimeConstraintKind.Target: AppendDetail(text, indent, "Target time", duration); break;
            case TimeConstraintKind.Cap: AppendDetail(text, indent, "Time cap", duration); break;
            case TimeConstraintKind.Minimum: AppendDetail(text, indent, "Minimum time", duration); break;
            case TimeConstraintKind.Window: AppendDetail(text, indent, "Work window", duration); break;
            case TimeConstraintKind.RemainingSegmentTime: AppendLine(text, indent, "Use the remaining segment time."); break;
            default: AppendLine(text, indent, "Time constraint unsupported."); break;
        }
    }

    private static void AppendIntent(WorkoutTextWriter text, int indent, WorkIntentPrescription? intent)
    {
        if (intent is null)
        {
            return;
        }

        AppendLine(text, indent, intent.WorkIntent switch
        {
            WorkIntent.Normal => null,
            WorkIntent.ForQuality => "Prioritize quality.",
            WorkIntent.ForTime => "Work for time.",
            WorkIntent.MaxEffort => "Use maximum effort.",
            WorkIntent.Practice => "Use this as practice.",
            WorkIntent.Technique => "Focus on technique.",
            _ => "Work intent unsupported."
        });
        foreach (var target in intent.MeasurementTargets)
            AppendDetail(text, indent, "Target", MeasurementTargetText.Format(target));
    }

    private static string? FormatScore(WorkoutScoreType score) =>
        score switch
        {
            WorkoutScoreType.None => null,
            WorkoutScoreType.Completed => "whether you completed the work",
            WorkoutScoreType.TimeToComplete => "finish time",
            WorkoutScoreType.CompletedRoundsAndExtraReps => "completed rounds and extra reps",
            WorkoutScoreType.TotalReps => "total reps",
            WorkoutScoreType.TotalLoad => "total load lifted",
            WorkoutScoreType.Distance => "distance",
            WorkoutScoreType.Calories => "calories",
            WorkoutScoreType.MaxLoad => "heaviest successful load",
            WorkoutScoreType.Quality => "movement quality",
            _ => "score type unsupported"
        };

    private static string? FormatEstimate(EstimatedDuration? estimate) =>
        estimate is null ? null : JoinDetails(
            estimate.Expected is { } expected ? FormatDuration(expected) : null,
            estimate.Minimum is { } minimum ? $"minimum {FormatDuration(minimum)}" : null,
            estimate.Maximum is { } maximum ? $"maximum {FormatDuration(maximum)}" : null);

    private static string FormatTechnique(MovementTechnique? technique) =>
        technique is { } value ? $" ({Humanize(value)})" : string.Empty;

    private static string EquipmentUnit(EquipmentMeasurementUnit unit) =>
        unit switch
        {
            EquipmentMeasurementUnit.Centimeters => "cm",
            EquipmentMeasurementUnit.Inches => "in",
            EquipmentMeasurementUnit.Degrees => "degrees",
            EquipmentMeasurementUnit.Kilograms => "kg",
            EquipmentMeasurementUnit.Pounds => "lb",
            _ => "(measurement unit unsupported)"
        };

    private static string FormatDuration(TimeSpan duration) =>
        FormatSeconds(duration.Ticks / (decimal)TimeSpan.TicksPerSecond);

    private static string FormatSeconds(decimal totalSeconds)
    {
        if (totalSeconds < 60)
        {
            return $"{Number(totalSeconds)} s";
        }

        var hours = decimal.Truncate(totalSeconds / 3600);
        var minutes = decimal.Truncate(totalSeconds % 3600 / 60);
        var seconds = totalSeconds % 60;
        var parts = new List<string>();
        if (hours > 0)
        {
            parts.Add($"{Number(hours)} h");
        }
        if (minutes > 0)
        {
            parts.Add($"{Number(minutes)} min");
        }
        if (seconds > 0)
        {
            parts.Add($"{Number(seconds)} s");
        }

        return string.Join(" ", parts);
    }

    private static string Number(decimal value) => value.ToString("G29", CultureInfo.InvariantCulture);

    private static string Humanize<T>(T value) where T : struct, Enum =>
        Enum.IsDefined(value) ? wordBoundary.Replace(value.ToString(), " ").ToLowerInvariant() : "value unsupported";
}
