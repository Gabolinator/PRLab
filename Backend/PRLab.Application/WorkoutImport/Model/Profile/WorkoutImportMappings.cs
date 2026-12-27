using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportMappings
{
    public IReadOnlyDictionary<string, IntensityLevel> Intensities { get; init; }
        = new Dictionary<string, IntensityLevel>();

    public IReadOnlyDictionary<string, WorkoutBlockType> BlockTypes { get; init; }
        = new Dictionary<string, WorkoutBlockType>();

    public IReadOnlyDictionary<string, WorkoutImportBlockHeading> StandaloneBlockHeadings { get; init; }
        = new Dictionary<string, WorkoutImportBlockHeading>();
}
