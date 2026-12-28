using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Formatting.Options;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.Formatting.Formatters.Shared;

internal sealed partial class WorkoutTextRenderer
{


    public string FormatWorkout(
        WorkoutPresentation workout,
        bool markdown = false,
        WorkoutFormattingOptions? formattingOptions = null)
    {
        ArgumentNullException.ThrowIfNull(workout);

        var options = formattingOptions ?? new WorkoutFormattingOptions();
        var text = new WorkoutTextWriter(markdown);
        text.Heading(1, string.IsNullOrWhiteSpace(workout.Name) ? "Workout name unspecified" : workout.Name);
        if (options.IncludeWorkoutDescription)
        {
            text.Note(0, null, workout.Description);
        }

        AppendDetail(text, 0, "Estimated duration", FormatEstimate(workout.EstimatedDuration));
        foreach (var diagnostic in workout.Diagnostics ?? [])
            AppendDetail(text, 0, "Review warning", diagnostic);
        if (workout.Blocks.Count == 0)
        {
            AppendLine(text, 0, "No workout blocks specified.");
        }

        foreach (var assignment in workout.Blocks.OrderBy(assignment => assignment.Sequence))
        {
            text.StartBlock();
            if (assignment.WorkoutBlock is { } block)
            {
                AppendBlock(text, block, assignment.Sequence, options);
            }
            else if (text.IsMarkdown)
            {
                text.Heading(2, $"Block {assignment.Sequence} — details unavailable");
            }
            else
            {
                AppendLine(text, 0, $"Block {assignment.Sequence}: details unavailable");
            }
        }

        return text.ToString().TrimEnd();
    }

    private static void AppendBlock(
        WorkoutTextWriter text,
        WorkoutBlockPresentation block,
        int sequence,
        WorkoutFormattingOptions options)
    {
        text.Heading(2, $"Block {sequence} — {(string.IsNullOrWhiteSpace(block.Name) ? "name unspecified" : block.Name)}");
        var repeat = block.BlockRepeatPrescription;
        if (repeat is { RepeatCount: > 1 })
        {
            text.Emphasized(1, $"Repeat this block {repeat.RepeatCount} times.");
        }
        else if (repeat is null || repeat.RepeatCount < 1)
        {
            AppendLine(text, 1, "Block repeat count unavailable.");
        }

        if (repeat is not null)
        {
            AppendDetail(text, 1, "Preparation", repeat.PrepareTime is { } preparation ? FormatDuration(preparation) : null);
            AppendDetail(text, 1, "Estimated duration per repeat", FormatEstimate(repeat.EstimatedRepeatDuration));
            AppendDetail(text, 1, "Rest between block repeats", FormatRest(repeat.RestBetweenRepeats));
            AppendDetail(text, 1, "Rest after block", FormatRest(repeat.RestAfterBlock));
        }

        foreach (var segment in block.Segments.OrderBy(segment => segment.Sequence))
        {
            AppendSegment(text, segment, options);
        }

        if (block.Segments.Count == 0)
        {
            AppendLine(text, 1, "No segments specified.");
        }
    }

    private static void AppendSegment(
        WorkoutTextWriter text,
        WorkoutSegmentPresentation segment,
        WorkoutFormattingOptions options)
    {
        text.Heading(3, $"Segment {segment.Sequence} — {(string.IsNullOrWhiteSpace(segment.Name) ? "name unspecified" : segment.Name)}");
        AppendLine(text, 2, segment.WorkMode switch
        {
            WorkMode.FixedWork => "Complete the prescribed work.",
            WorkMode.ForTime or WorkMode.ForTimeWithCap => "Complete the work as quickly as possible.",
            WorkMode.MaxWorkInTime => "Complete as much work as possible in the work window.",
            WorkMode.Intervals => "Work in intervals.",
            _ => "Work mode unsupported."
        });

        if (segment.IntervalPrescription is { } interval)
        {
            var scope = interval.Scope switch
            {
                IntervalScope.PerStep => "one interval per step",
                IntervalScope.PerSegment => "one interval per segment",
                IntervalScope.PerBlockRepeat => "one interval per block repeat",
                _ => "interval scope unsupported"
            };
            var clock = interval.StartsOnClock ? "start on the clock" : "clock-aligned starts are not required";
            var timing = interval.StartsOnClock ? $"Every {FormatDuration(interval.Duration)}" : $"{FormatDuration(interval.Duration)} intervals";
            AppendLine(text, 2, $"{timing} · {scope} · {clock}");
        }
        else if (segment.WorkMode == WorkMode.Intervals)
        {
            AppendLine(text, 2, "Interval timing unavailable.");
        }

        AppendTimeConstraint(text, 2, segment.TimeConstraint);
        if (segment.TimeConstraint is null && segment.WorkMode is WorkMode.ForTimeWithCap or WorkMode.MaxWorkInTime)
        {
            AppendLine(text, 2, "Time limit unavailable.");
        }

        if (segment.Intent is null)
            AppendLine(text, 2, "Work intent unavailable.");
        else
            AppendIntent(text, 2, segment.Intent);
        AppendDetail(text, 2, "Estimated duration", FormatEstimate(segment.EstimatedSegmentDuration));
        if (options.IncludeScoringInstructions)
        {
            AppendDetail(text, 2, "Record", FormatScore(segment.ScoreType));
        }

        AppendDetail(text, 2, "Default rest after an exercise step", FormatRest(segment.RestAfterStep));

        foreach (var step in segment.Steps.OrderBy(step => step.Sequence))
        {
            AppendStep(text, step, options);
            foreach (var diagnostic in step.Diagnostics ?? [])
                AppendDetail(text, 3, "Review warning", diagnostic);
        }

        if (segment.Steps.Count == 0)
        {
            AppendLine(text, 2, "No steps specified.");
        }

        AppendDetail(text, 2, "Rest after segment", FormatRest(segment.RestAfterSegment));
    }

    private static void AppendStep(
        WorkoutTextWriter text,
        WorkoutStepPresentation step,
        WorkoutFormattingOptions options)
    {
        switch (step.StepKind)
        {
            case WorkoutStepKind.Exercise:
                AppendExerciseStep(text, step, options);
                return;
            case WorkoutStepKind.Rest:
                text.Emphasized(2, $"{step.Sequence}. Rest — {FormatRest(step.Rest) ?? "duration unavailable"}");
                break;
            case WorkoutStepKind.Instruction:
                text.Emphasized(2, $"{step.Sequence}. Instruction");
                break;
            case WorkoutStepKind.Preparation:
                text.Emphasized(2, $"{step.Sequence}. Preparation");
                AppendDetail(text, 3, "Rest", FormatRest(step.Rest));
                break;
            default:
                text.Emphasized(2, $"{step.Sequence}. Unsupported step");
                break;
        }

        text.Note(3, null, step.Notes);
        if (step.Prescription is { } prescription)
        {
            AppendPrescription(text, prescription, step);
            if (prescription.Notes != step.Notes)
            {
                text.Note(3, "Prescription note", prescription.Notes);
            }
        }
    }

    private static void AppendExerciseStep(
        WorkoutTextWriter text,
        WorkoutStepPresentation step,
        WorkoutFormattingOptions options)
    {
        var exercise = step.Exercise;
        var component = exercise?.Steps.Count == 1 ? exercise.Steps.Single() : null;
        var name = exercise?.Name ?? "Exercise name unavailable";
        text.Emphasized(2, $"{step.Sequence}. {name}{FormatTechnique(component?.Movement?.Technique)}");

        var prescription = step.Prescription;
        if (prescription is not null)
        {
            AppendPrescription(text, prescription, step);
            if (prescription.WorkTarget is null && prescription.Partition?.RepeatDetails.Any(repeat => repeat.WorkTarget is not null) != true)
            {
                AppendLine(text, 3, "Workout work target unspecified.");
            }
        }
        else
        {
            AppendLine(text, 3, "Workout prescription unavailable.");
        }

        if (!text.IsMarkdown) AppendExerciseNotes(text, step);

        if (exercise is null)
        {
            AppendLine(text, 3, "Movement, equipment, execution, and assistance details unavailable.");
            if (text.IsMarkdown) AppendExerciseNotes(text, step);
            return;
        }

        if (options.IncludeExerciseDescriptions)
        {
            text.Note(3, "Exercise description", exercise.Description);
        }

        AppendExerciseComponents(text, exercise, step, options);
        if (text.IsMarkdown) AppendExerciseNotes(text, step);
    }

    private static void AppendExerciseNotes(WorkoutTextWriter text, WorkoutStepPresentation step)
    {
        text.Note(3, "Note", step.Notes);
        if (step.Prescription?.Notes != step.Notes)
        {
            text.Note(3, "Prescription note", step.Prescription?.Notes);
        }
    }

    private static void AppendExerciseComponents(
        WorkoutTextWriter text,
        ExercisePresentation exercise,
        WorkoutStepPresentation step,
        WorkoutFormattingOptions options)
    {
        var prescription = step.Prescription;
        string EquipmentName(EquipmentId id) =>
            exercise.EquipmentNames.GetValueOrDefault(id) ?? "equipment name unavailable";

        var equipment = options.IncludeEquipment ? exercise.Equipment : null;
        var assistance = exercise.Assistance;
        var execution = exercise.Execution;
        if (options.IncludeEquipment && equipment is null) AppendResolutionFailure(text, "Equipment");
        if (assistance is null) AppendResolutionFailure(text, "Assistance");
        if (execution is null) AppendResolutionFailure(text, "Repetition execution");
        foreach (var configuration in equipment?.ExerciseWide ?? [])
        {
            AppendDetail(text, 3, "Exercise-wide equipment", FormatEquipment(configuration, EquipmentName(configuration.EquipmentId)));
        }

        if (exercise.Steps.Count == 0)
        {
            AppendLine(text, 3, "No internal movement steps available.");
        }

        foreach (var component in exercise.Steps.OrderBy(component => component.Sequence))
        {
            var nested = exercise.Steps.Count > 1;
            var indent = nested ? 4 : 3;
            if (nested)
            {
                var movementName = component.Movement?.Name ?? "Movement name unavailable";
                text.Group(3, $"Movement {component.Sequence} — {movementName}{FormatTechnique(component.Movement?.Technique)}");
                AppendDetail(text, indent, "Component work", FormatWork(component.Target));
                AppendDetail(text, indent, "Component load", FormatLoad(component.LoadTarget, step.LoadReferenceNames));
                foreach (var target in step.Measurements
                    .Where(item => item.ExerciseStepId == component.Id))
                    AppendDetail(text, indent, "Component target", MeasurementTargetText.Format(target.Target));
                AppendDetail(text, indent, "Rest after component", FormatRest(component.TransitionAfterStep));
            }
            else if (component.Movement is null)
            {
                AppendLine(text, indent, "Movement details unavailable. Catalog equipment and position details may be incomplete.");
            }

            if (component.SideExecutionResolutionFailed)
                AppendResolutionFailure(text, "Side execution", text.IsMarkdown ? indent : 3);
            AppendLine(text, indent, FormatSideExecution(component.EffectiveSideExecution));
            AppendDetail(text, indent, "Rest between reps", FormatRest(component.RestBetweenReps));
            if (options.IncludeEquipment)
            {
                AppendEquipment(text, indent, equipment?.Steps.SingleOrDefault(step => step.ExerciseStepId == component.Id), EquipmentName);
            }
            AppendExecution(text, indent, execution?.GetValueOrDefault(component.Id), component.Movement);
            AppendAssistance(text, indent, assistance?.GetValueOrDefault(component.Id), EquipmentName);
            if (assistance is not null && prescription?.AssistanceOverrides.Any(item =>
                item.ExerciseStepId == component.Id && item.Configurations.Count == 0) == true)
            {
                AppendDetail(text, indent, "Assistance", "none.");
            }
        }
    }

    private static void AppendResolutionFailure(WorkoutTextWriter text, string label, int indent = 3) =>
        AppendLine(text, indent, $"{label} could not be resolved from the recorded configuration.");
    private static void AppendEquipment(
        WorkoutTextWriter text, int indent, EffectiveExerciseStepEquipment? equipment, Func<EquipmentId, string> equipmentName)
    {
        if (equipment is null)
        {
            return;
        }

        foreach (var configuration in equipment.Configurations)
        {
            AppendDetail(text, indent, "Equipment", FormatEquipment(configuration, equipmentName(configuration.EquipmentId)));
        }

        foreach (var group in equipment.UnresolvedRequiredGroups)
        {
            AppendDetail(text, indent, "Required equipment (selection unspecified)", string.Join(" / ", group.Select(equipmentName)));
        }
    }

    private static string FormatEquipment(EquipmentConfiguration configuration, string name)
    {
        var quantity = configuration.Quantity is { } count ? $"{count} × " : string.Empty;
        var usage = configuration.Usage switch
        {
            null => string.Empty,
            EquipmentUsage.On => "on ",
            _ => "usage unsupported · "
        };
        var measurement = configuration.Measurement is { } setting
            ? $" · {Humanize(setting.Type)} {Number(setting.Value)} {EquipmentUnit(setting.Unit)}"
            : string.Empty;
        return $"{usage}{quantity}{name}{measurement}";
    }

    private static void AppendExecution(WorkoutTextWriter text, int indent, RepExecutionDetails? execution, MovementPresentation? movement)
    {
        if (execution is null)
        {
            return;
        }

        AppendDetail(text, indent, "Lowering phase", FormatPhase(execution.Eccentric));
        AppendDetail(text, indent, "Lifting phase", FormatPhase(execution.Concentric));
        foreach (var stationary in execution.PositionExecutions)
        {
            var intent = stationary.Intent switch
            {
                RepPositionExecutionIntent.Pause => "Pause",
                RepPositionExecutionIntent.IsometricHold => "Hold",
                _ => "Stationary execution (intent unsupported)"
            };
            var position = movement?.PositionNames.GetValueOrDefault(stationary.PositionId) ?? "position name unavailable";
            var duration = stationary.DurationSeconds is { } seconds ? $" for {FormatDuration(TimeSpan.FromSeconds(seconds))}" : string.Empty;
            text.Detail(indent, "Execution", $"{intent} at {position}{duration} each rep.", includePlainTextLabel: false);
        }

        AppendDetail(text, indent, "Execution instructions", execution.Intent);
    }

    private static string? FormatPhase(RepPhaseExecutionDetails? phase)
    {
        if (phase is null)
        {
            return null;
        }

        var intent = phase.Intent is { } value ? Humanize(value) : null;
        var duration = phase.DurationSeconds is { } seconds ? FormatDuration(TimeSpan.FromSeconds(seconds)) : null;
        return JoinDetails(intent, duration);
    }

    private static void AppendAssistance(
        WorkoutTextWriter text, int indent, IReadOnlyList<AssistanceConfiguration>? assistance, Func<EquipmentId, string> equipmentName)
    {
        foreach (var configuration in assistance ?? [])
        {
            var mechanism = configuration.Mechanism switch
            {
                AssistanceMechanism.SelfSupport => "self-support",
                AssistanceMechanism.Equipment => "equipment assistance",
                AssistanceMechanism.Partner => "partner assistance",
                _ => "assistance mechanism unsupported"
            };
            var effect = configuration.Effect switch
            {
                AssistanceEffect.None => "effect unspecified",
                AssistanceEffect.Stability => "for stability",
                AssistanceEffect.ForceReduction => "to reduce the required force",
                AssistanceEffect.Stability | AssistanceEffect.ForceReduction => "for stability and to reduce the required force",
                _ => "effect unsupported"
            };
            AppendDetail(text, indent, "Assistance", JoinDetails(mechanism, effect,
                configuration.EquipmentId is { } id ? equipmentName(id) : null, configuration.Instructions));
        }
    }

    private static void AppendDetail(WorkoutTextWriter text, int indent, string label, string? value)
    {
        text.Detail(indent, label, value);
    }

    private static void AppendLine(WorkoutTextWriter text, int indent, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        foreach (var line in value.ReplaceLineEndings("\n").Split('\n'))
        {
            text.Line(indent, line);
        }
    }

    private static string? JoinDetails(params string?[] parts)
    {
        var visibleParts = parts.Where(part => !string.IsNullOrWhiteSpace(part));
        var result = string.Join(" · ", visibleParts);
        return result.Length > 0 ? result : null;
    }
}
