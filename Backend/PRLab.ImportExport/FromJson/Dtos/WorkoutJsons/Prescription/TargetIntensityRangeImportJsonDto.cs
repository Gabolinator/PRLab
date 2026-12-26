using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record TargetIntensityRangeImportJsonDto
{
    public decimal MinValue { get; init; }

    public decimal MaxValue { get; init; }

    public static TargetIntensityRangeImportJsonDto? FromRange(
        TargetIntensityRange? range)
    {
        if (range is null)
        {
            return null;
        }

        return new TargetIntensityRangeImportJsonDto
        {
            MinValue = range.MinValue,
            MaxValue = range.MaxValue
        };
    }
}