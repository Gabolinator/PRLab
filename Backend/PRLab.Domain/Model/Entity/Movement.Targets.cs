using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    public void SetDefaultWorkTargetType(
        WorkTargetType targetType,
        User? changedBy = null)
    {
        if (!AllowedWorkTargetTypes.Contains(targetType))
        {
            AddAllowedWorkTargetTypeWithoutAudit(targetType);
        }

        if (DefaultWorkTargetType == targetType)
        {
            return;
        }

        DefaultWorkTargetType = targetType;
        MarkUpdated(changedBy);
    }

    public void AddAllowedWorkTargetType(
        WorkTargetType targetType,
        User? changedBy = null)
    {
        if (AllowedWorkTargetTypes.Contains(targetType))
        {
            return;
        }

        AddAllowedWorkTargetTypeWithoutAudit(targetType);

        MarkUpdated(changedBy);
    }

    public void RemoveAllowedWorkTargetType(
        WorkTargetType targetType,
        User? changedBy = null)
    {
        if (DefaultWorkTargetType == targetType)
        {
            throw new InvalidOperationException(
                "Cannot remove the default work target type from allowed work target types.");
        }

        var allowedWorkTarget = allowedWorkTargets
            .FirstOrDefault(allowedWorkTarget => allowedWorkTarget.TargetType == targetType);

        if (allowedWorkTarget is null)
        {
            return;
        }

        allowedWorkTargets.Remove(allowedWorkTarget);

        MarkUpdated(changedBy);
    }
    
    private void SetWorkTargetTypesDuringCreation(
        WorkTargetType defaultWorkTargetType,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes)
    {
        DefaultWorkTargetType = defaultWorkTargetType;

        var targetTypes = allowedWorkTargetTypes is null || allowedWorkTargetTypes.Count == 0
            ? [defaultWorkTargetType]
            : allowedWorkTargetTypes.ToHashSet();

        targetTypes.Add(defaultWorkTargetType);

        foreach (var targetType in targetTypes)
        {
            AddAllowedWorkTargetTypeWithoutAudit(targetType);
        }
    }

    private void AddAllowedWorkTargetTypeWithoutAudit(WorkTargetType targetType)
    {
        if (AllowedWorkTargetTypes.Contains(targetType))
        {
            return;
        }

        allowedWorkTargets.Add(
            MovementAllowedWorkTarget.New(
                Id,
                targetType));
    }
    
    public bool SetAllowedLoadTargetTypes(
        IReadOnlyCollection<LoadTargetType> targetTypes,
        User? changedBy = null)
    {
        if (!ReplaceAllowedLoadTargetTypes(targetTypes))
        {
            return false;
        }

        MarkUpdated(changedBy);
        return true;
    }

    private bool ReplaceAllowedLoadTargetTypes(IReadOnlyCollection<LoadTargetType> targetTypes)
    {
        ArgumentNullException.ThrowIfNull(targetTypes);
        if (targetTypes.Any(type => !Enum.IsDefined(type)))
        {
            throw new ArgumentOutOfRangeException(nameof(targetTypes), "Unknown load target type.");
        }

        var normalizedTypes = targetTypes.Distinct().Order().ToList();
        if (allowedLoadTargetTypes.SequenceEqual(normalizedTypes))
        {
            return false;
        }

        allowedLoadTargetTypes = normalizedTypes;
        return true;
    }

    private bool ReplaceAllowedWorkTargetTypes(
        IReadOnlyCollection<WorkTargetType> updatedTargetTypes)
    {
        var normalizedTargetTypes = updatedTargetTypes.ToHashSet();

        normalizedTargetTypes.Add(DefaultWorkTargetType);

        if (AllowedWorkTargetTypes.SetEquals(normalizedTargetTypes))
        {
            return false;
        }

        var targetTypesToRemove = allowedWorkTargets
            .Where(allowedWorkTarget => !normalizedTargetTypes.Contains(allowedWorkTarget.TargetType))
            .ToList();

        foreach (var allowedWorkTarget in targetTypesToRemove)
        {
            allowedWorkTargets.Remove(allowedWorkTarget);
        }

        var existingTargetTypes = allowedWorkTargets
            .Select(allowedWorkTarget => allowedWorkTarget.TargetType)
            .ToHashSet();

        var targetTypesToAdd = normalizedTargetTypes
            .Where(targetType => !existingTargetTypes.Contains(targetType))
            .ToList();

        foreach (var targetType in targetTypesToAdd)
        {
            allowedWorkTargets.Add(
                MovementAllowedWorkTarget.New(
                    Id,
                    targetType));
        }

        return true;
    }
}
