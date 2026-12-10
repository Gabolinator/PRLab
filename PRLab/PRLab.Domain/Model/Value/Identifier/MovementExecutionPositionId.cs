using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Value.Identifier;

public record struct MovementExecutionPositionId(Guid Value)
{
    public static MovementExecutionPositionId New() => new(CoreUtilities.GuidGenerator.New());

    public static MovementExecutionPositionId FromGuid(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(MovementExecutionPositionId id) => id.Value;

    public static explicit operator MovementExecutionPositionId(Guid value) => new(value);
}
