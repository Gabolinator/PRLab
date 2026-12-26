using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Movement;

public sealed record LoadMovementAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMovementSuccessAction(Guid RequestId, ImmutableArray<MovementGetDTO> Movements);

public sealed record LoadMovementFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadMovementDetailsAction(Guid MovementId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMovementDetailsSuccessAction(Guid RequestId, MovementGetDTO Movement);

public sealed record LoadMovementDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateMovementAction(Guid RequestId, MovementPostDTO Movement);

public sealed record UpdateMovementAction(Guid RequestId, Guid MovementId, MovementPutDTO Movement);

public sealed record MovementSubmissionSuccessAction(Guid RequestId, MovementGetDTO Movement);

public sealed record MovementSubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record ChangeMovementVisibilityAction(Guid MovementId, VisibilityScope Visibility)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeMovementVisibilitySuccessAction(Guid RequestId, Guid MovementId, VisibilityScope Visibility);

public sealed record ChangeMovementVisibilityFailureAction(Guid RequestId, Guid MovementId, ApiErrorResult Error);

public sealed record DeleteMovementAction(Guid MovementId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteMovementSuccessAction(Guid RequestId, Guid MovementId);
public sealed record DeleteMovementFailureAction(Guid RequestId, Guid MovementId, ApiErrorResult Error);

public sealed record MovementImportCommittedAction;
