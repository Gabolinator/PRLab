using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record MeasurementOverrideImportJsonDto(
    MeasurementType Type,
    MeasurementAggregation Aggregation,
    MeasurementTargetImportJsonDto? Target,
    int? ExerciseStepSequence = null)
{
    public static MeasurementOverrideImportJsonDto FromDomain(MeasurementOverride item, ExerciseEntity? exercise) =>
        new(item.Type, item.Aggregation, MeasurementTargetImportJsonDto.FromTarget(item.Target),
            item.ExerciseStepId is { } id
                ? exercise?.Steps.SingleOrDefault(step => step.Id == id)?.Sequence
                    ?? throw new InvalidOperationException($"Cannot export measurement override for missing exercise step '{id}'.")
                : null);

    public MeasurementOverride ToDomain(ExerciseEntity exercise)
    {
        var id = ExerciseStepSequence is { } sequence
            ? exercise.Steps.SingleOrDefault(step => step.Sequence == sequence)?.Id
                ?? throw new ArgumentException($"Exercise '{exercise.Name}' has no step {sequence}.")
            : (ExerciseStepsId?)null;
        if (Target is null) return MeasurementOverride.Suppress(Type, Aggregation, id);
        var target = Target.ToTarget();
        if (target.Type != Type || target.Aggregation != Aggregation)
        {
            throw new ArgumentException("Measurement override target must match its type and aggregation.");
        }

        return MeasurementOverride.Replace(target, id);
    }
}
