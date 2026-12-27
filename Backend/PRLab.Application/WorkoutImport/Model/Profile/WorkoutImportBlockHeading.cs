using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Workout;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed record WorkoutImportBlockHeading
{
    public required WorkoutBlockType BlockType { get; init; }

    public IntensityLevel? Intensity { get; init; }
}
