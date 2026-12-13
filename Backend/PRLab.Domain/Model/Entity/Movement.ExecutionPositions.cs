using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private readonly List<MovementExecutionPosition> executionPositions = [];
    private readonly List<MovementDefaultExecutionPosition> defaultExecutionPositions = [];

    public IReadOnlyCollection<MovementExecutionPosition> ExecutionPositions => executionPositions.AsReadOnly();
    public IReadOnlyCollection<MovementDefaultExecutionPosition> DefaultExecutionPositions => defaultExecutionPositions.AsReadOnly();
    public MovementExecutionPositionId? DefaultPausePositionId => FindDefault(RepPositionExecutionIntent.Pause)?.PositionId;
    public MovementExecutionPosition? DefaultPausePosition =>
        GetDefaultExecutionPosition(RepPositionExecutionIntent.Pause);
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
        foreach (var entry in defaultExecutionPositions.Where(entry => entry.PositionId == id))
        {
            var supported = entry.Intent == RepPositionExecutionIntent.Pause ? supportsPause : supportsIsometricHold;
            if (!supported)
            {
                throw new InvalidOperationException($"Clear or change the default {entry.Intent} position before disabling its capability.");
            }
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
        if (defaultExecutionPositions.Any(entry => entry.PositionId == id))
        {
            throw new InvalidOperationException("Clear or change the execution defaults that reference this position before removing it.");
        }

        executionPositions.Remove(position);
        MarkUpdated(changedBy);
    }

    public bool SetDefaultPausePosition(MovementExecutionPositionId id, User? changedBy = null) =>
        SetDefaultExecutionPosition(RepPositionExecutionIntent.Pause, id, changedBy);

    public bool ClearDefaultPausePosition(User? changedBy = null) =>
        ClearDefaultExecutionPosition(RepPositionExecutionIntent.Pause, changedBy);

    public MovementExecutionPosition? GetDefaultExecutionPosition(RepPositionExecutionIntent intent) =>
        FindDefault(intent) is { } entry ? GetExecutionPosition(entry.PositionId) : null;

    public bool SetDefaultExecutionPosition(
        RepPositionExecutionIntent intent,
        MovementExecutionPositionId positionId,
        User? changedBy = null)
    {
        var entry = FindDefault(intent);
        var position = RequireExecutionPosition(positionId);
        if (!position.Supports(intent))
        {
            throw new ArgumentException($"The default position must support {intent}.", nameof(positionId));
        }

        if (entry?.PositionId == positionId)
        {
            return false;
        }

        if (entry is null)
        {
            defaultExecutionPositions.Add(new MovementDefaultExecutionPosition(intent, positionId));
        }
        else
        {
            entry.ChangePosition(positionId);
        }

        MarkUpdated(changedBy);
        return true;
    }

    public bool ClearDefaultExecutionPosition(RepPositionExecutionIntent intent, User? changedBy = null)
    {
        if (FindDefault(intent) is not { } entry)
        {
            return false;
        }

        defaultExecutionPositions.Remove(entry);
        MarkUpdated(changedBy);
        return true;
    }

    public MovementExecutionPosition? GetExecutionPosition(MovementExecutionPositionId id) =>
        executionPositions.Find(position => position.Id == id);

    private MovementDefaultExecutionPosition? FindDefault(RepPositionExecutionIntent intent)
    {
        if (!System.Enum.IsDefined(intent))
        {
            throw new ArgumentOutOfRangeException(nameof(intent));
        }

        return defaultExecutionPositions.Find(entry => entry.Intent == intent);
    }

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
