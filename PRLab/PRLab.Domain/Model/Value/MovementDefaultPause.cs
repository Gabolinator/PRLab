using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value;

public sealed class MovementDefaultPause
{
    public MovementExecutionPositionId PositionId { get; private set; }

    private MovementDefaultPause()
    {
    }

    internal MovementDefaultPause(MovementExecutionPositionId positionId) => PositionId = positionId;

    internal void ChangePosition(MovementExecutionPositionId positionId) => PositionId = positionId;
}
