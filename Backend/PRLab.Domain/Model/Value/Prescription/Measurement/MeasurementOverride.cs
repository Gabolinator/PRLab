using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.Prescription.Measurement;

public sealed record MeasurementOverride
{
    public MeasurementType Type { get; private init; }
    public MeasurementAggregation Aggregation { get; private init; }
    public ExerciseStepsId? ExerciseStepId { get; private init; }
    public MeasurementTarget? Target { get; private init; }

    private MeasurementOverride() { }

    [JsonConstructor]
    private MeasurementOverride(MeasurementType type, MeasurementAggregation aggregation,
        ExerciseStepsId? exerciseStepId, MeasurementTarget? target)
    {
        if (!System.Enum.IsDefined(type) || !System.Enum.IsDefined(aggregation) ||
            exerciseStepId is { Value: var id } && id == Guid.Empty ||
            target is not null && (target.Type != type || target.Aggregation != aggregation))
        {
            throw new ArgumentException("Measurement override must identify a valid measurement and scope.");
        }

        Type = type;
        Aggregation = aggregation;
        ExerciseStepId = exerciseStepId;
        Target = target;
    }

    public static MeasurementOverride Replace(MeasurementTarget target, ExerciseStepsId? exerciseStepId = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        return new MeasurementOverride(target.Type, target.Aggregation, exerciseStepId, target);
    }

    public static MeasurementOverride Suppress(MeasurementType type,
        MeasurementAggregation aggregation = MeasurementAggregation.Unspecified, ExerciseStepsId? exerciseStepId = null) =>
        new(type, aggregation, exerciseStepId, null);
}
