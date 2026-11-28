using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportMappings
{
    public IReadOnlyDictionary<string, WorkoutTrainingIntensity> Intensities { get; init; }
        = new Dictionary<string, WorkoutTrainingIntensity>();

    public IReadOnlyDictionary<string, WorkoutBlockType> BlockTypes { get; init; }
        = new Dictionary<string, WorkoutBlockType>();
}
