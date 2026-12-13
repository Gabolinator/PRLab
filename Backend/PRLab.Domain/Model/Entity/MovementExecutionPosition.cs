using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed class MovementExecutionPosition
{
    public bool Supports(RepPositionExecutionIntent intent) =>
        intent switch
        {
            RepPositionExecutionIntent.Pause => SupportsPause,
            RepPositionExecutionIntent.IsometricHold => SupportsIsometricHold,
            _ => false
        };

    private const MovementPositionType ValidRoles =
        MovementPositionType.Start | MovementPositionType.Intermediate | MovementPositionType.End;

    public MovementExecutionPositionId Id { get; private set; }
    public MovementId MovementId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NameKey { get; private set; } = string.Empty;
    public MovementPositionType PositionType { get; private set; }
    public bool SupportsPause { get; private set; }
    public bool SupportsIsometricHold { get; private set; }

    private MovementExecutionPosition()
    {
    }

    internal MovementExecutionPosition(
        MovementExecutionPositionId id,
        MovementId movementId,
        string name,
        MovementPositionType positionType,
        bool supportsPause,
        bool supportsIsometricHold)
    {
        DomainGuard.NotEmptyId(id.Value, nameof(id));
        DomainGuard.NotEmptyId(movementId.Value, nameof(movementId));

        Id = id;
        MovementId = movementId;
        Update(name, positionType, supportsPause, supportsIsometricHold);
    }

    internal bool Update(
        string name,
        MovementPositionType positionType,
        bool supportsPause,
        bool supportsIsometricHold)
    {
        DomainGuard.NotEmptyName(name, nameof(name));
        if ((positionType & ~ValidRoles) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(positionType), "Position classification contains undefined flags.");
        }

        var trimmedName = name.Trim();
        var nameKey = FormatingUtilities.NormalizeNameKey(trimmedName);
        if (trimmedName.Length > 150 || nameKey.Length is 0 or > 150)
        {
            throw new ArgumentException("Position name and normalized name must contain 1 to 150 characters.", nameof(name));
        }

        if (Name == trimmedName && PositionType == positionType &&
            SupportsPause == supportsPause && SupportsIsometricHold == supportsIsometricHold)
        {
            return false;
        }

        Name = trimmedName;
        NameKey = nameKey;
        PositionType = positionType;
        SupportsPause = supportsPause;
        SupportsIsometricHold = supportsIsometricHold;
        return true;
    }
}
