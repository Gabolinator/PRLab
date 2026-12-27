using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using DomainPaceTarget = PRLab.Domain.Model.Value.Prescription.Intensity.PaceTarget;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record MeasurementTargetImportJsonDto
{
    public MeasurementType Type { get; init; }
    public MeasurementAggregation Aggregation { get; init; }

    public decimal? Value { get; init; }

    public MeasurementTargetRangeImportJsonDto? Range { get; init; }

    public PaceTargetImportJsonDto? PaceTarget { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IntensityLevel? Level { get; init; }

    public static MeasurementTargetImportJsonDto? FromTarget(
        MeasurementTarget? MeasurementTarget)
    {
        if (MeasurementTarget is null)
        {
            return null;
        }

        return new MeasurementTargetImportJsonDto
        {
            Type = MeasurementTarget.Type,
            Aggregation = MeasurementTarget.Aggregation,
            Value = MeasurementTarget.Value,
            Range = MeasurementTargetRangeImportJsonDto.FromRange(MeasurementTarget.Range),
            PaceTarget = PaceTargetImportJsonDto.FromPaceTarget(MeasurementTarget.PaceTarget),
            Level = MeasurementTarget.Level
        };
    }

    public MeasurementTarget ToTarget()
    {
        var range = Range is { } rangeDto
            ? MeasurementTargetRange.New(rangeDto.MinValue, rangeDto.MaxValue)
            : null;
        var pace = PaceTarget is { } paceDto
            ? DomainPaceTarget.New(paceDto.Unit, paceDto.Duration)
            : null;

        return MeasurementTarget.New(
            Type,
            Value,
            range,
            pace,
            Level, Aggregation);
    }
}
