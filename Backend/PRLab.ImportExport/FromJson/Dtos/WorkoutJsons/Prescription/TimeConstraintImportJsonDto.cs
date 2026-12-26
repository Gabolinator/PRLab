using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Prescription.Time;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record TimeConstraintImportJsonDto
{
    public TimeConstraintKind Kind { get; init; }

    public TimeSpan? Duration { get; init; }

    public static TimeConstraintImportJsonDto? FromTimeConstraint(
        TimeConstraint? timeConstraint)
    {
        if (timeConstraint is null)
        {
            return null;
        }

        return new TimeConstraintImportJsonDto
        {
            Kind = timeConstraint.Kind,
            Duration = timeConstraint.Duration
        };
    }
}