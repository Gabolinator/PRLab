using System.Globalization;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Application.WorkoutFormatting;

public static class MeasurementTargetText
{
    public static string Format(MeasurementTarget target)
    {
        var prefix = target.Aggregation == MeasurementAggregation.Unspecified ? "" : $"{target.Aggregation} ";
        if (target.PaceTarget is { } pace)
        {
            var distance = pace.Unit switch { PaceUnit.Per500Meters => "500 m", PaceUnit.PerMile => "mi", _ => "km" };
            return $"{prefix}{pace.Duration:c} per {distance} pace";
        }

        if (target.Level is { } level) return $"{prefix}{level} intensity";

        var value = target.Range is { } range ? $"{Number(range.MinValue)}–{Number(range.MaxValue)}" : Number(target.Value!.Value);
        var formatted = target.Type switch
        {
            MeasurementType.Rpe => $"RPE {value}",
            MeasurementType.HeartRate => $"{value} bpm",
            MeasurementType.RepsInTheTank => $"{value} reps in reserve",
            MeasurementType.PercentMaxHeartRate => $"{value}% of maximum heart rate",
            MeasurementType.Watts => $"{value} W",
            MeasurementType.CaloriesPerHour => $"{value} cal/h",
            MeasurementType.Zone => $"zone {value}",
            MeasurementType.CyclingCadence => $"{value} rpm",
            MeasurementType.RunningCadence => $"{value} steps/min",
            MeasurementType.StrokeRate => $"{value} strokes/min",
            MeasurementType.Speed => $"{value} m/s ({SpeedKilometersPerHour(target)} km/h)",
            _ => $"{target.Type} {value}"
        };
        return prefix + formatted;
    }

    private static string Number(decimal value) => value.ToString("G29", CultureInfo.InvariantCulture);

    private static string SpeedKilometersPerHour(MeasurementTarget target) => target.Range is { } range
        ? $"{Number(decimal.Round(range.MinValue * 3.6m, 4))}–{Number(decimal.Round(range.MaxValue * 3.6m, 4))}"
        : Number(decimal.Round(target.Value!.Value * 3.6m, 4));
}
