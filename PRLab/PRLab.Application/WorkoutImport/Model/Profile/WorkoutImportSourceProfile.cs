using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public abstract class WorkoutImportSourceProfile
{
    public abstract WorkoutImportSourceFormat Format { get; }
}