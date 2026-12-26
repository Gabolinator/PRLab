using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Rest;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record RestTargetImportJsonDto
{
    public RestPolicy Policy { get; init; }

    public int? Seconds { get; init; }

    public int? MinimumSeconds { get; init; }

    public int? MaximumSeconds { get; init; }

    public static RestTargetImportJsonDto? FromRestTarget(RestTarget? restTarget)
    {
        if (restTarget is null)
        {
            return null;
        }

        return new RestTargetImportJsonDto
        {
            Policy = restTarget.Policy,
            Seconds = restTarget.Seconds,
            MinimumSeconds = restTarget.MinimumSeconds,
            MaximumSeconds = restTarget.MaximumSeconds
        };
    }
}