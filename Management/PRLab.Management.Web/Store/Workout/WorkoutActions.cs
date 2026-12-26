using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Workout;

public sealed record LoadWorkoutAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadWorkoutSuccessAction(Guid RequestId, ImmutableArray<WorkoutGetDTO> Workouts);

public sealed record LoadWorkoutFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadWorkoutDetailsAction(Guid WorkoutId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadWorkoutDetailsSuccessAction(Guid RequestId, WorkoutGetDTO Workout);

public sealed record LoadWorkoutDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateWorkoutAction(Guid RequestId, WorkoutPostDTO Workout);

public sealed record UpdateWorkoutAction(Guid RequestId, Guid WorkoutId, WorkoutPutDTO Workout);

public sealed record WorkoutSubmissionSuccessAction(Guid RequestId, WorkoutGetDTO Workout);

public sealed record WorkoutSubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record ChangeWorkoutVisibilityAction(Guid WorkoutId, VisibilityScope Visibility)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeWorkoutVisibilitySuccessAction(Guid RequestId, Guid WorkoutId, VisibilityScope Visibility);

public sealed record ChangeWorkoutVisibilityFailureAction(Guid RequestId, Guid WorkoutId, ApiErrorResult Error);

public sealed record DeleteWorkoutAction(Guid WorkoutId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteWorkoutSuccessAction(Guid RequestId, Guid WorkoutId);
public sealed record DeleteWorkoutFailureAction(Guid RequestId, Guid WorkoutId, ApiErrorResult Error);

public sealed record WorkoutImportCommittedAction;
