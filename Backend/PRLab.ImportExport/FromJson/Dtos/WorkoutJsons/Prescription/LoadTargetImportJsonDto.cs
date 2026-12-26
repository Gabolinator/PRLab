using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Load;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record LoadTargetImportJsonDto
{
    public decimal? Value { get; init; }

    public LoadTargetType Type { get; init; }

    public LoadUnit? Unit { get; init; }

    public int? ReferenceRepMax { get; init; }

    public LoadReferenceImportJsonDto? LoadReference { get; init; }

    public static LoadTargetImportJsonDto? FromLoadTarget(LoadTarget? loadTarget)
    {
        if (loadTarget is null)
        {
            return null;
        }

        return new LoadTargetImportJsonDto
        {
            Value = loadTarget.Value,
            Type = loadTarget.Type,
            Unit = loadTarget.Unit,
            ReferenceRepMax = loadTarget.ReferenceRepMax,
            LoadReference = LoadReferenceImportJsonDto.FromLoadReference(
                loadTarget.LoadReference)
        };
    }
}