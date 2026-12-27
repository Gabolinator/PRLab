using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Policies;

public static class MeasurementTargetResolver
{
    public static void Validate(Exercise exercise, WorkoutStepPrescription? prescription)
    {
        var ids = exercise.Steps.Select(step => step.Id).ToHashSet();
        var allOverrides = (prescription?.MeasurementOverrides ?? []).Concat(
            (prescription?.Partition?.RepeatDetails ?? []).SelectMany(repeat => repeat.MeasurementOverrides));
        if (allOverrides.Any(item => item.ExerciseStepId is { } id && !ids.Contains(id)))
        {
            throw new ArgumentException("Measurement override points to a movement step outside the exercise.");
        }

        if (exercise.Steps.Count == 1)
        {
            ValidateSingleMovementScope(prescription?.MeasurementOverrides ?? []);
            foreach (var repeat in prescription?.Partition?.RepeatDetails ?? [])
            {
                ValidateSingleMovementScope(repeat.MeasurementOverrides);
            }
        }
    }

    public static IReadOnlyList<EffectiveMeasurementTarget> Resolve(WorkIntentPrescription? segmentIntent,
        Exercise? exercise, WorkoutStepPrescription? prescription, WorkRepeatPrescription? repeat = null)
    {
        if (exercise is not null) Validate(exercise, prescription);
        var segmentTargets = (segmentIntent?.MeasurementTargets ?? [])
            .Select(target => new EffectiveMeasurementTarget(target, MeasurementTargetScope.Segment, Inherited: true));
        var singleMovement = exercise?.Steps.Count == 1;
        var defaults = (exercise?.Steps ?? [])
            .SelectMany(step => step.MeasurementTargets.Select(target => new EffectiveMeasurementTarget(target,
                singleMovement ? MeasurementTargetScope.Exercise : MeasurementTargetScope.Movement,
                singleMovement ? null : step.Id, Inherited: true)));
        var effective = defaults.ToDictionary(target => Key(target.ExerciseStepId, target.Target.Type, target.Target.Aggregation));
        Apply(effective, prescription?.MeasurementOverrides ?? [], singleMovement, repeat: false);
        if (repeat is null)
        {
            return segmentTargets.Concat(effective.Values).ToArray();
        }

        // Aggregate targets continue to describe their original scope. Only unaggregated or
        // instantaneous exercise targets can be inherited as requirements of an individual repeat.
        var aggregateTargets = effective.Values.Where(item => item.Target.Aggregation is not
            (MeasurementAggregation.Unspecified or MeasurementAggregation.Instantaneous)).ToList();
        var repeatTargets = effective.Values.Where(item => item.Target.Aggregation is
            MeasurementAggregation.Unspecified or MeasurementAggregation.Instantaneous)
            .ToDictionary(item => Key(item.ExerciseStepId, item.Target.Type, item.Target.Aggregation),
                item => item with { Inherited = true });
        Apply(repeatTargets, repeat.MeasurementOverrides, singleMovement, repeat: true);
        return segmentTargets.Concat(aggregateTargets).Concat(repeatTargets.Values).ToArray();
    }

    private static void ValidateSingleMovementScope(IReadOnlyList<MeasurementOverride> overrides)
    {
        if (overrides.DistinctBy(item => (item.Type, item.Aggregation)).Count() != overrides.Count)
        {
            throw new ArgumentException("A single-movement exercise cannot override the same measurement twice.");
        }
    }

    private static (ExerciseStepsId?, MeasurementType, MeasurementAggregation) Key(ExerciseStepsId? id,
        MeasurementType type, MeasurementAggregation aggregation) => (id, type, aggregation);

    private static void Apply(Dictionary<(ExerciseStepsId?, MeasurementType, MeasurementAggregation), EffectiveMeasurementTarget> effective,
        IReadOnlyList<MeasurementOverride> overrides, bool singleMovement, bool repeat)
    {
        foreach (var item in overrides)
        {
            var id = singleMovement ? null : item.ExerciseStepId;
            var key = Key(id, item.Type, item.Aggregation);
            if (item.Target is null) effective.Remove(key);
            else effective[key] = new EffectiveMeasurementTarget(item.Target, repeat ? MeasurementTargetScope.WorkRepeat :
                id.HasValue ? MeasurementTargetScope.Movement : MeasurementTargetScope.Exercise, id);
        }
    }
}
