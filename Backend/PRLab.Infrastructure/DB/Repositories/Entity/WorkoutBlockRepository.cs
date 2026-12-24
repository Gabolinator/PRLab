using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.Infrastructure.DB.Repositories.Entity;

public class WorkoutBlockRepository(PRLabPgDBContext db) : IWorkoutBlockRepository
{
    public Task<WorkoutBlock?> GetTrackedByIdAsync(WorkoutBlockId workoutBlockId, CancellationToken ct) =>
        db.WorkoutBlocks.AsSplitQuery()
            .Include(block => block.Segments).ThenInclude(segment => segment.Steps)
            .FirstOrDefaultAsync(block => block.Id == workoutBlockId && !block.Audit.IsDeleted, ct);

    public Task<bool> HasOtherAssignmentsAsync(WorkoutBlockId workoutBlockId, WorkoutBlockAssignmentId assignmentId, CancellationToken ct) =>
        db.WorkoutBlockAssignments.AnyAsync(assignment => assignment.WorkoutBlockId == workoutBlockId && assignment.Id != assignmentId, ct);
}
