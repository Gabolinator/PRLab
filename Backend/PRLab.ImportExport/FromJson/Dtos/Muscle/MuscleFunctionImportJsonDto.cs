using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.ImportExport.FromJson.Dtos.Muscle;

public sealed record MuscleFunctionImportJsonDto
{
    public MuscleFunction Function { get; init; }

    public MuscleFunctionRole Role { get; init; }

    public static MuscleFunctionImportJsonDto FromMuscleFunction(
        Domain.Model.Join.MuscleFunctionAssignment muscleFunction)
    {
        ArgumentNullException.ThrowIfNull(muscleFunction);

        return new MuscleFunctionImportJsonDto
        {
            Function = muscleFunction.Function,
            Role = muscleFunction.Role,
        };
    }
}