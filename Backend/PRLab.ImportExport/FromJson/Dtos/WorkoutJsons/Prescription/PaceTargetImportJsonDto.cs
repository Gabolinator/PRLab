using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record PaceTargetImportJsonDto
{
    public PaceUnit Unit { get; init; }

    public TimeSpan Duration { get; init; }

    public static PaceTargetImportJsonDto? FromPaceTarget(PaceTarget? paceTarget)
    {
        if (paceTarget is null)
        {
            return null;
        }

        return new PaceTargetImportJsonDto
        {
            Unit = paceTarget.Unit,
            Duration = paceTarget.Duration
        };
    }
}