using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.Domain.Model.Value;

public sealed class MovementDefaultExecutionPosition
{
    public RepPositionExecutionIntent Intent { get; private set; }
    public MovementExecutionPositionId PositionId { get; private set; }

    private MovementDefaultExecutionPosition()
    {
    }

    internal MovementDefaultExecutionPosition(RepPositionExecutionIntent intent, MovementExecutionPositionId positionId)
    {
        Intent = intent;
        PositionId = positionId;
    }

    internal void ChangePosition(MovementExecutionPositionId positionId) => PositionId = positionId;
}
