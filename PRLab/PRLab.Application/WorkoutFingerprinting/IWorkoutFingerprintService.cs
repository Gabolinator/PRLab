using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.WorkoutStructure;

namespace PRLab.Application.WorkoutFingerprinting;

public interface IWorkoutFingerprintService
{
    string CalculateFingerprint(Workout workout);

    string CalculateFingerprint(WorkoutBlock block);
}
