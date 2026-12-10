using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private readonly List<MovementExecutionPosition> executionPositions = [];
    private MovementDefaultPause? defaultPause;

    public IReadOnlyCollection<MovementExecutionPosition> ExecutionPositions => executionPositions.AsReadOnly();
    public MovementExecutionPositionId? DefaultPausePositionId => defaultPause?.PositionId;
    public MovementExecutionPosition? DefaultPausePosition =>
        DefaultPausePositionId is { } id ? GetExecutionPosition(id) : null;
    public bool SupportsPause => executionPositions.Any(position => position.SupportsPause);
    public bool SupportsIsometricHold => executionPositions.Any(position => position.SupportsIsometricHold);

    public MovementExecutionPosition AddExecutionPosition(
        string name,
        MovementPositionType positionType,
        bool supportsPause,
        bool supportsIsometricHold,
        User? changedBy = null) =>
        AddExecutionPosition(MovementExecutionPositionId.New(), name, positionType,
            supportsPause, supportsIsometricHold, changedBy);

    public MovementExecutionPosition AddExecutionPosition(
        MovementExecutionPositionId id,
        string name,
        MovementPositionType positionType,
        bool supportsPause,
        bool supportsIsometricHold,
        User? changedBy = null)
    {
        var position = new MovementExecutionPosition(id, Id, name, positionType, supportsPause, supportsIsometricHold);
        if (GetExecutionPosition(id) is not null)
        {
            throw new ArgumentException("The execution position ID already exists on this movement.", nameof(id));
        }

        EnsureUniquePositionName(position.NameKey, id);
        executionPositions.Add(position);
        MarkUpdated(changedBy);
        return position;
    }

    public bool UpdateExecutionPosition(
        MovementExecutionPositionId id,
        string name,
        MovementPositionType positionType,
        bool supportsPause,
        bool supportsIsometricHold,
        User? changedBy = null)
    {
        var position = RequireExecutionPosition(id);
        if (DefaultPausePositionId == id && !supportsPause)
        {
            throw new InvalidOperationException("Clear or change the default pause position before disabling its pause support.");
        }

        DomainGuard.NotEmptyName(name, nameof(name));
        EnsureUniquePositionName(FormatingUtilities.NormalizeNameKey(name.Trim()), id);
        if (!position.Update(name, positionType, supportsPause, supportsIsometricHold))
        {
            return false;
        }

        MarkUpdated(changedBy);
        return true;
    }

    public void RemoveExecutionPosition(MovementExecutionPositionId id, User? changedBy = null)
    {
        var position = RequireExecutionPosition(id);
        if (DefaultPausePositionId == id)
        {
            throw new InvalidOperationException("Clear or change the default pause position before removing it.");
        }

        executionPositions.Remove(position);
        MarkUpdated(changedBy);
    }

    public bool SetDefaultPausePosition(MovementExecutionPositionId id, User? changedBy = null)
    {
        var position = RequireExecutionPosition(id);
        if (!position.SupportsPause)
        {
            throw new ArgumentException("The default position must support pauses.", nameof(id));
        }

        if (DefaultPausePositionId == id)
        {
            return false;
        }

        if (defaultPause is null)
        {
            defaultPause = new MovementDefaultPause(id);
        }
        else
        {
            defaultPause.ChangePosition(id);
        }

        MarkUpdated(changedBy);
        return true;
    }

    public bool ClearDefaultPausePosition(User? changedBy = null)
    {
        if (defaultPause is null)
        {
            return false;
        }

        defaultPause = null;
        MarkUpdated(changedBy);
        return true;
    }

    public MovementExecutionPosition? GetExecutionPosition(MovementExecutionPositionId id) =>
        executionPositions.Find(position => position.Id == id);

    private MovementExecutionPosition RequireExecutionPosition(MovementExecutionPositionId id) =>
        GetExecutionPosition(id) ?? throw new ArgumentException("The execution position does not belong to this movement.", nameof(id));

    private void EnsureUniquePositionName(string nameKey, MovementExecutionPositionId id)
    {
        if (executionPositions.Any(position => position.Id != id && position.NameKey == nameKey))
        {
            throw new ArgumentException("The execution position name already exists on this movement.", "name");
        }
    }
}
