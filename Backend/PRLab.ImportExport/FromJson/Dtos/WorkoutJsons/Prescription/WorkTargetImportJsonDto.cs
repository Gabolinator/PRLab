using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record WorkTargetImportJsonDto
{
    public decimal Value { get; init; }

    public WorkTargetType TargetType { get; init; }

    public WorkTargetScope Scope { get; init; }

    public static WorkTargetImportJsonDto? FromWorkTarget(WorkTarget? workTarget)
    {
        if (workTarget is null)
        {
            return null;
        }

        return new WorkTargetImportJsonDto
        {
            Value = workTarget.Value,
            TargetType = workTarget.TargetType,
            Scope = workTarget.Scope
        };
    }
}