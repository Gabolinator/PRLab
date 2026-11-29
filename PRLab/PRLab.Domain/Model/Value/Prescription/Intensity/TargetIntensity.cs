using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;

namespace PRLab.Domain.Model.Value.Prescription.Intensity;

public sealed record TargetIntensity
{
    public IntensityMeasureType Type { get; init; }

    public decimal? Value { get; init; }

    public TargetIntensityRange? Range { get; init; }

    public PaceTarget? PaceTarget { get; init; }

    public IntensityLevel? Level { get; init; }

    private TargetIntensity()
    {
        // EF Core
    }

    private TargetIntensity(
        IntensityMeasureType type,
        decimal? value,
        TargetIntensityRange? range,
        PaceTarget? paceTarget,
        IntensityLevel? level = null)
    {
        ValidateOrThrow(
            type,
            value,
            range,
            paceTarget,
            level);

        Type = type;
        Value = value;
        Range = range;
        PaceTarget = paceTarget;
        Level = level;
    }

    public static TargetIntensity New(
        IntensityMeasureType type,
        decimal? value = null,
        TargetIntensityRange? range = null,
        PaceTarget? paceTarget = null,
        IntensityLevel? level = null) =>
        new(
            type,
            value,
            range,
            paceTarget,
            level);

    public static TargetIntensity Qualitative(IntensityLevel level) =>
        New(
            IntensityMeasureType.Qualitative,
            level: level);

    public static TargetIntensity CaloriesPerHour(decimal value) =>
        NewValue(IntensityMeasureType.CaloriesPerHour, value);

    public static TargetIntensity CaloriesPerHourRange(decimal minValue, decimal maxValue) =>
        NewRange(
            IntensityMeasureType.CaloriesPerHour,
            minValue,
            maxValue);

    public static TargetIntensity Rpe(decimal value)
    {
        return NewValue(IntensityMeasureType.Rpe, value);
    }

    public static TargetIntensity RpeRange(decimal minValue, decimal maxValue)
    {
        return NewRange(IntensityMeasureType.Rpe, minValue, maxValue);
    }

    public static TargetIntensity HeartRate(decimal bpm)
    {
        return NewValue(IntensityMeasureType.HeartRate, bpm);
    }

    public static TargetIntensity HeartRateRange(decimal minBpm, decimal maxBpm)
    {
        return NewRange(IntensityMeasureType.HeartRate, minBpm, maxBpm);
    }

    public static TargetIntensity PercentMaxHeartRate(decimal percent)
    {
        return NewValue(IntensityMeasureType.PercentMaxHeartRate, percent);
    }

    public static TargetIntensity PercentMaxHeartRateRange(decimal minPercent, decimal maxPercent)
    {
        return NewRange(IntensityMeasureType.PercentMaxHeartRate, minPercent, maxPercent);
    }

    public static TargetIntensity RepsInTheTank(decimal reps)
    {
        return NewValue(IntensityMeasureType.RepsInTheTank, reps);
    }

    public static TargetIntensity Pace(PaceTarget paceTarget)
    {
        ArgumentNullException.ThrowIfNull(paceTarget);

        return NewPace(
            IntensityMeasureType.Pace,
            paceTarget);
    }

    public static TargetIntensity PacePerKilometer(TimeSpan pace)
    {
        return Pace(PaceTarget.PerKilometer(pace));
    }

    public static TargetIntensity PacePerMile(TimeSpan pace)
    {
        return Pace(PaceTarget.PerMile(pace));
    }

    public static TargetIntensity SplitPer500Meters(TimeSpan split)
    {
        return NewPace(
            IntensityMeasureType.SplitTime,
            PaceTarget.Per500Meters(split));
    }

    public static TargetIntensity Watts(decimal value)
    {
        return NewValue(IntensityMeasureType.Watts, value);
    }

    public static TargetIntensity WattsRange(decimal minValue, decimal maxValue)
    {
        return NewRange(IntensityMeasureType.Watts, minValue, maxValue);
    }

    public static TargetIntensity Zone(decimal zone)
    {
        return NewValue(IntensityMeasureType.Zone, zone);
    }

    private static TargetIntensity NewValue(
        IntensityMeasureType type,
        decimal value) =>
        New(
            type,
            value: value);

    private static TargetIntensity NewRange(
        IntensityMeasureType type,
        decimal minValue,
        decimal maxValue) =>
        New(
            type,
            range: TargetIntensityRange.New(minValue, maxValue));

    private static TargetIntensity NewPace(
        IntensityMeasureType type,
        PaceTarget paceTarget) =>
        New(
            type,
            paceTarget: paceTarget);

    private static void ValidateOrThrow(
        IntensityMeasureType type,
        decimal? value,
        TargetIntensityRange? range,
        PaceTarget? paceTarget,
        IntensityLevel? level)
    {
        if (!System.Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported intensity type.");
        }

        var providedCount = 0;

        if (value is not null)
        {
            providedCount++;
        }

        if (range is not null)
        {
            providedCount++;
        }

        if (paceTarget is not null)
        {
            providedCount++;
        }

        if (level is not null)
        {
            providedCount++;
        }

        if (providedCount != 1)
        {
            throw new ArgumentException("Target intensity must provide exactly one value, range, pace target, or level.");
        }

        if ((type == IntensityMeasureType.Qualitative) != level.HasValue)
        {
            throw new ArgumentException("An intensity level is required for qualitative intensity and is exclusive to it.", nameof(level));
        }

        if (level is { } intensityLevel && !System.Enum.IsDefined(intensityLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Unsupported intensity level.");
        }

        if (SupportsPaceTarget(type) != (paceTarget is not null))
        {
            throw new ArgumentException($"Invalid pace target for {type} intensity.", nameof(paceTarget));
        }

        if (paceTarget is not null &&
            (!System.Enum.IsDefined(paceTarget.Unit) || paceTarget.Duration <= TimeSpan.Zero))
        {
            throw new ArgumentException("Pace target requires a defined unit and positive duration.", nameof(paceTarget));
        }

        if (value is { } numericValue)
        {
            ValidateIntensityValue(type, numericValue);
        }

        if (range is not null)
        {
            ValidateIntensityRange(type, range.MinValue, range.MaxValue);
        }
    }

    private static bool SupportsPaceTarget(IntensityMeasureType type)
    {
        return type is IntensityMeasureType.Pace or IntensityMeasureType.SplitTime;
    }

    private static void ValidateIntensityRange(
        IntensityMeasureType type,
        decimal minValue,
        decimal maxValue)
    {
        if (minValue > maxValue)
        {
            throw new ArgumentException("Minimum intensity cannot be greater than maximum intensity.");
        }

        ValidateIntensityValue(type, minValue);
        ValidateIntensityValue(type, maxValue);
    }

    private static void ValidateIntensityValue(
        IntensityMeasureType type,
        decimal value)
    {
        if (value < 0)
        {
            throw new ArgumentException("Intensity value cannot be negative.", nameof(value));
        }

        switch (type)
        {
            case IntensityMeasureType.Rpe:
                if (value > 10)
                {
                    throw new ArgumentException("RPE must be between 0 and 10.");
                }
                break;

            case IntensityMeasureType.PercentMaxHeartRate:
                if (value > 100)
                {
                    throw new ArgumentException("Percent max heart rate must be between 0 and 100.");
                }
                break;

            case IntensityMeasureType.Zone:
                if (value < 1 || value > 5)
                {
                    throw new ArgumentException("Zone must be between 1 and 5.");
                }
                break;

            case IntensityMeasureType.HeartRate:
            case IntensityMeasureType.RepsInTheTank:
            case IntensityMeasureType.Watts:
            case IntensityMeasureType.CaloriesPerHour:
                if (value <= 0)
                {
                    throw new ArgumentException("Intensity value must be greater than zero.");
                }
                break;

            default:
                throw new ArgumentException($"{type} does not support numeric intensity.", nameof(type));
        }
    }
}
