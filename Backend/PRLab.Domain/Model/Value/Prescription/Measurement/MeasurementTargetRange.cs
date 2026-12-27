using System.Text.Json.Serialization;

namespace PRLab.Domain.Model.Value.Prescription.Measurement;

public sealed record MeasurementTargetRange
{
    public decimal MinValue { get; private init; }

    public decimal MaxValue { get; private init; }

    private MeasurementTargetRange()
    {
        // EF Core
    }

    [JsonConstructor]
    private MeasurementTargetRange(decimal minValue, decimal maxValue)
    {
        if (minValue < 0 || minValue > maxValue)
        {
            throw new ArgumentException("Measurement range must have a non-negative minimum no greater than its maximum.");
        }

        MinValue = minValue;
        MaxValue = maxValue;
    }

    public static MeasurementTargetRange New(decimal minValue, decimal maxValue) => new(minValue, maxValue);
}
