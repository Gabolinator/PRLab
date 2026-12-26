using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Time;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record IntervalPrescriptionImportJsonDto
{
    public TimeSpan Duration { get; init; }

    public IntervalScope Scope { get; init; }

    public bool StartsOnClock { get; init; }

    public static IntervalPrescriptionImportJsonDto? FromIntervalPrescription(
        IntervalPrescription? intervalPrescription)
    {
        if (intervalPrescription is null)
        {
            return null;
        }

        return new IntervalPrescriptionImportJsonDto
        {
            Duration = intervalPrescription.Duration,
            Scope = intervalPrescription.Scope,
            StartsOnClock = intervalPrescription.StartsOnClock
        };
    }
}