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
        Join(value.WorkIntent.ToString(), Intensity(value.TargetIntensity));

    public static IEnumerable<(string Label, string? Value)> Prescription(WorkoutStepPrescription value)
    {
        yield return ("Work target", Work(value.WorkTarget));
        yield return ("Load target", Load(value.LoadTarget));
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
                    Intensity(repeat.TargetIntensity), Rest(repeat.RestAfterRepeat), repeat.Notes));
        }
    }

    private static string? Work(WorkTarget? value) => value is null ? null : $"{value.Value} {value.TargetType} · {value.Scope}";

    private static string? Load(LoadTarget? value)
    {
        if (value is null) return null;
        var reference = value.LoadReference;
        return Join(value.Type.ToString(), value.Value?.ToString("G"), value.Unit?.ToString(),
            value.ReferenceRepMax is { } repMax ? $"{repMax} RM reference" : null,
            reference is null ? null : $"{reference.Kind}: {reference.Name ?? reference.ExerciseId?.ToString() ?? reference.MovementId?.ToString()}");
    }

    private static string? Intensity(TargetIntensity? value) => value is null ? null :
        Join(value.Type.ToString(), value.Value?.ToString("G"), value.Level?.ToString(),
            value.Range is { } range ? $"{range.MinValue}–{range.MaxValue}" : null,
            value.PaceTarget is { } pace ? $"{Seconds(pace.Duration)} {pace.Unit}" : null);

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
