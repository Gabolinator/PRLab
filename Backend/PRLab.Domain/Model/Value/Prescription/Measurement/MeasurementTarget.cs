using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.Domain.Model.Value.Prescription.Measurement;

public sealed record MeasurementTarget
{
    public MeasurementType Type { get; private init; }
    public MeasurementAggregation Aggregation { get; private init; }
    public decimal? Value { get; private init; }
    public MeasurementTargetRange? Range { get; private init; }
    public PaceTarget? PaceTarget { get; private init; }
    public IntensityLevel? Level { get; private init; }

    private MeasurementTarget() { }

    [JsonConstructor]
    private MeasurementTarget(MeasurementType type, decimal? value, MeasurementTargetRange? range,
        PaceTarget? paceTarget, IntensityLevel? level, MeasurementAggregation aggregation)
    {
        if (!System.Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "Unsupported measurement type.");
        }

        if (!System.Enum.IsDefined(aggregation))
        {
            throw new ArgumentOutOfRangeException(nameof(aggregation), "Unsupported measurement aggregation.");
        }

        var providedCount = (value.HasValue ? 1 : 0) + (range is not null ? 1 : 0) +
            (paceTarget is not null ? 1 : 0) + (level.HasValue ? 1 : 0);
        if (providedCount != 1 || (type == MeasurementType.Qualitative) != level.HasValue ||
            (type == MeasurementType.Pace) != (paceTarget is not null))
        {
            throw new ArgumentException("Measurement target must provide exactly one applicable numeric value, range, pace target or qualitative level.");
        }

        if (level is { } qualitative && !System.Enum.IsDefined(qualitative))
        {
            throw new ArgumentOutOfRangeException(nameof(level), "Unsupported qualitative intensity level.");
        }

        if (value is { } numeric)
        {
            ValidateValue(type, numeric);
        }

        if (range is not null)
        {
            ValidateValue(type, range.MinValue);
            ValidateValue(type, range.MaxValue);
        }

        Type = type;
        Aggregation = aggregation;
        Value = value;
        Range = range;
        PaceTarget = paceTarget;
        Level = level;
    }

    public static MeasurementTarget New(MeasurementType type, decimal? value = null,
        MeasurementTargetRange? range = null, PaceTarget? paceTarget = null, IntensityLevel? level = null,
        MeasurementAggregation aggregation = MeasurementAggregation.Unspecified) =>
        new(type, value, range, paceTarget, level, aggregation);

    public static MeasurementTarget Qualitative(IntensityLevel level) => New(MeasurementType.Qualitative, level: level);
    public static MeasurementTarget CaloriesPerHour(decimal value) => New(MeasurementType.CaloriesPerHour, value);
    public static MeasurementTarget CaloriesPerHourRange(decimal minValue, decimal maxValue) => NewRange(MeasurementType.CaloriesPerHour, minValue, maxValue);
    public static MeasurementTarget Rpe(decimal value) => New(MeasurementType.Rpe, value);
    public static MeasurementTarget RpeRange(decimal minValue, decimal maxValue) => NewRange(MeasurementType.Rpe, minValue, maxValue);
    public static MeasurementTarget HeartRate(decimal bpm) => New(MeasurementType.HeartRate, bpm);
    public static MeasurementTarget HeartRateRange(decimal minBpm, decimal maxBpm) => NewRange(MeasurementType.HeartRate, minBpm, maxBpm);
    public static MeasurementTarget PercentMaxHeartRate(decimal percent) => New(MeasurementType.PercentMaxHeartRate, percent);
    public static MeasurementTarget PercentMaxHeartRateRange(decimal minPercent, decimal maxPercent) => NewRange(MeasurementType.PercentMaxHeartRate, minPercent, maxPercent);
    public static MeasurementTarget RepsInTheTank(decimal reps) => New(MeasurementType.RepsInTheTank, reps);
    public static MeasurementTarget Pace(PaceTarget paceTarget) => New(MeasurementType.Pace, paceTarget: paceTarget);
    public static MeasurementTarget PacePerKilometer(TimeSpan pace) => Pace(PaceTarget.PerKilometer(pace));
    public static MeasurementTarget PacePerMile(TimeSpan pace) => Pace(PaceTarget.PerMile(pace));
    public static MeasurementTarget SplitPer500Meters(TimeSpan split) => Pace(PaceTarget.Per500Meters(split));
    public static MeasurementTarget Watts(decimal value) => New(MeasurementType.Watts, value);
    public static MeasurementTarget WattsRange(decimal minValue, decimal maxValue) => NewRange(MeasurementType.Watts, minValue, maxValue);
    public static MeasurementTarget Zone(decimal zone) => New(MeasurementType.Zone, zone);

    public MeasurementTarget Copy() => New(Type, Value,
        Range is { } range ? MeasurementTargetRange.New(range.MinValue, range.MaxValue) : null,
        PaceTarget is { } pace ? PaceTarget.New(pace.Unit, pace.Duration) : null, Level, Aggregation);

    private static MeasurementTarget NewRange(MeasurementType type, decimal min, decimal max) =>
        New(type, range: MeasurementTargetRange.New(min, max));

    private static void ValidateValue(MeasurementType type, decimal value)
    {
        var valid = type switch
        {
            MeasurementType.Rpe => value is >= 0 and <= 10,
            MeasurementType.PercentMaxHeartRate => value is >= 0 and <= 100,
            MeasurementType.Zone => value is >= 1 and <= 5,
            MeasurementType.RepsInTheTank or MeasurementType.HeartRate or MeasurementType.Watts or
                MeasurementType.CaloriesPerHour or MeasurementType.CyclingCadence or MeasurementType.RunningCadence or
                MeasurementType.Speed or MeasurementType.StrokeRate => value > 0,
            _ => false
        };
        if (!valid)
        {
            throw new ArgumentException($"Invalid value for {type}.", nameof(value));
        }
    }
}
