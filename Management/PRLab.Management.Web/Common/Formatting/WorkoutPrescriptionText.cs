using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Common.Formatting;

internal static class WorkoutPrescriptionText
{
    public static string? Seconds(TimeSpan? value) => value is { } time ? $"{time.TotalSeconds:G} s" : null;

    public static string? Duration(EstimatedDuration? value) => value is null ? null : Join(
        value.Expected is { } expected ? $"Expected {Seconds(expected)}" : null,
        value.Minimum is { } minimum ? $"Minimum {Seconds(minimum)}" : null,
        value.Maximum is { } maximum ? $"Maximum {Seconds(maximum)}" : null);

    public static string? Constraint(TimeConstraint? value) => value is null ? null : Join(value.Kind.ToString(), Seconds(value.Duration));

    public static string? Interval(IntervalPrescription? value) => value is null ? null :
        Join(value.Scope.ToString(), Seconds(value.Duration), value.StartsOnClock ? "Starts on clock" : "Starts off clock");

    public static string? Rest(RestTarget? value) => value is null ? null : value.Policy switch
    {
        RestPolicy.Range => $"{value.MinimumSeconds}–{value.MaximumSeconds} s",
        RestPolicy.Fixed or RestPolicy.NoMoreThan or RestPolicy.AtLeast => $"{value.Policy} · {value.Seconds} s",
        _ => value.Policy.ToString()
    };

    public static string? Intent(WorkIntentPrescription? value) => value is null ? null :
        Join(value.WorkIntent.ToString(), string.Join(" · ", (value.MeasurementTargets ?? []).Select(Measurement)));

    public static IEnumerable<(string Label, string? Value)> Prescription(WorkoutStepPrescription value)
    {
        yield return ("Work target", Work(value.WorkTarget));
        yield return ("Load target", Load(value.LoadTarget));
        foreach (var item in value.MeasurementOverrides ?? [])
            yield return ("Measurement override", item.Target is { } target ? Measurement(target) : $"Suppress {item.Type} ({item.Aggregation})");
        yield return ("Rest after step", Rest(value.RestAfterStep));
        yield return ("Time constraint", Constraint(value.TimeConstraint));
        yield return ("Estimated duration", Duration(value.EstimatedStepDuration));
        yield return ("Intent override", Intent(value.IntentOverride));
        yield return ("Side execution", value.SideExecution?.ToString());
        yield return ("Prescription notes", value.Notes);

        if (value.Partition is { } partition)
        {
            yield return ("Partition", Join(partition.Strategy.ToString(), partition.RepeatCount is { } count ? $"{count} repeats" : null,
                Rest(partition.RestBetweenRepeats)));
            foreach (var repeat in (partition.RepeatDetails ?? []).OrderBy(repeat => repeat.Sequence))
                yield return ($"Repeat {repeat.Sequence}", Join(Work(repeat.WorkTarget), Load(repeat.LoadTarget),
                    string.Join(" · ", (repeat.MeasurementOverrides ?? []).Select(item => item.Target is { } target ? Measurement(target) : $"Suppress {item.Type}")), Rest(repeat.RestAfterRepeat), repeat.Notes));
        }
    }

    private static string? Work(WorkTarget? value) => value is null ? null : $"{value.Value} {value.TargetType} · {value.Scope}";

    public static string MeasurementUnit(MeasurementType type) => type switch
    {
        MeasurementType.HeartRate => "(bpm)", MeasurementType.CyclingCadence => "(rpm)",
        MeasurementType.RunningCadence => "(steps/min)", MeasurementType.StrokeRate => "(strokes/min)",
        MeasurementType.Speed => "(m/s)", MeasurementType.Watts => "(W)", MeasurementType.CaloriesPerHour => "(cal/h)",
        MeasurementType.PercentMaxHeartRate => "(%)", _ => ""
    };

    public static string Measurement(MeasurementTarget value) => Join(value.Type.ToString(),
        value.Aggregation == MeasurementAggregation.Unspecified ? null : value.Aggregation.ToString(),
        value.Value?.ToString("G"), value.Level?.ToString(),
        value.Range is { } range ? $"{range.MinValue}–{range.MaxValue}" : null,
        value.PaceTarget is { } pace ? $"{Seconds(pace.Duration)} {pace.Unit}" : null, MeasurementUnit(value.Type));

    private static string? Load(LoadTarget? value)
    {
        if (value is null) return null;
        var reference = value.LoadReference;
        return Join(value.Type.ToString(), value.Value?.ToString("G"), value.Unit?.ToString(),
            value.ReferenceRepMax is { } repMax ? $"{repMax} RM reference" : null,
            reference is null ? null : $"{reference.Kind}: {reference.Name ?? reference.ExerciseId?.ToString() ?? reference.MovementId?.ToString()}");
    }

    public static string? Phase(RepPhaseExecutionDetails? value) => value is null ? null :
        Join(value.Intent?.ToString(), value.DurationSeconds is { } duration ? $"{duration} s" : null);

    public static string ExerciseStep(ExerciseGetDTO? exercise, Guid? id)
    {
        if (id is null) return "Whole exercise";
        var step = exercise?.Blocks?.FirstOrDefault(step => step.Id == id);
        return step is null ? id.Value.ToString() : $"{step.Sequence}. {step.Movement.Name}";
    }

    private static string Join(params string?[] values) => string.Join(" · ", values.Where(value => !string.IsNullOrWhiteSpace(value)));
}
