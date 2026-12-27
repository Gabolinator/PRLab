using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record MeasurementTargetRangeImportJsonDto
{
    public decimal MinValue { get; init; }

    public decimal MaxValue { get; init; }

    public static MeasurementTargetRangeImportJsonDto? FromRange(
        MeasurementTargetRange? range)
    {
        if (range is null)
        {
            return null;
        }

        return new MeasurementTargetRangeImportJsonDto
        {
            MinValue = range.MinValue,
            MaxValue = range.MaxValue
        };
    }
}