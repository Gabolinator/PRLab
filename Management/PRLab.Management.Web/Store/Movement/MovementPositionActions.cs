using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Movement;

public sealed record SaveMovementPositionAction(Guid MovementId, Guid? PositionId, MovementExecutionPositionWriteDTO Position)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record DeleteMovementPositionAction(Guid MovementId, Guid PositionId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeMovementDefaultPositionAction(Guid MovementId, RepPositionExecutionIntent Intent, Guid? PositionId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record MovementPositionSuccessAction(Guid MovementId, Guid RequestId);
public sealed record MovementPositionFailureAction(Guid MovementId, Guid RequestId, ApiErrorResult Error);
