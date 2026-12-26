using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Exercise;

public sealed record LoadExerciseAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadExerciseSuccessAction(Guid RequestId, ImmutableArray<ExerciseGetDTO> Exercises);

public sealed record LoadExerciseFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadExerciseDetailsAction(Guid ExerciseId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadExerciseDetailsSuccessAction(Guid RequestId, ExerciseGetDTO Exercise);

public sealed record LoadExerciseDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateExerciseAction(Guid RequestId, ExercisePostDTO Exercise);

public sealed record UpdateExerciseAction(Guid RequestId, Guid ExerciseId, ExercisePutDTO Exercise);

public sealed record ExerciseSubmissionSuccessAction(Guid RequestId, ExerciseGetDTO Exercise);

public sealed record ExerciseSubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record ChangeExerciseVisibilityAction(Guid ExerciseId, VisibilityScope Visibility)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeExerciseVisibilitySuccessAction(Guid RequestId, Guid ExerciseId, VisibilityScope Visibility);

public sealed record ChangeExerciseVisibilityFailureAction(Guid RequestId, Guid ExerciseId, ApiErrorResult Error);

public sealed record DeleteExerciseAction(Guid ExerciseId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteExerciseSuccessAction(Guid RequestId, Guid ExerciseId);
public sealed record DeleteExerciseFailureAction(Guid RequestId, Guid ExerciseId, ApiErrorResult Error);

public sealed record ExerciseImportCommittedAction;
