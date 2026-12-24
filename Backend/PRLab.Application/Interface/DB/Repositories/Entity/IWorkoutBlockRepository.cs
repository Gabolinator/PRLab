using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutStructure;

namespace PRLab.Application.Interface.DB.Repositories.Entity;

public interface IWorkoutBlockRepository
{
    Task<WorkoutBlock?> GetTrackedByIdAsync(WorkoutBlockId workoutBlockId, CancellationToken ct);
    Task<bool> HasOtherAssignmentsAsync(WorkoutBlockId workoutBlockId, WorkoutBlockAssignmentId assignmentId, CancellationToken ct);
}
