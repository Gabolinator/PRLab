using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private HashSet<EquipmentId> EquipmentIDs => EquipmentRequirements
        .Select(movementEquipment => movementEquipment.EquipmentId)
        .ToHashSet();

    public void AddRequiredEquipmentOption(
        EquipmentId equipmentId,
        string groupKey,
        User? changedBy = null)
    {
        AddEquipmentRequirement(
            equipmentId,
            groupKey,
            EquipmentRequirementKind.RequiredGroup,
            changedBy);
    }

    public void AddOptionalEquipment(
        EquipmentId equipmentId,
        string groupKey,
        User? changedBy = null)
    {
        AddEquipmentRequirement(
            equipmentId,
            groupKey,
            EquipmentRequirementKind.Optional,
            changedBy);
    }

    private void AddEquipmentRequirement(
        EquipmentId equipmentId,
        string groupKey,
        EquipmentRequirementKind kind,
        User? changedBy = null)
    {
        var normalizedGroupKey = groupKey.Trim().ToLowerInvariant();

        var alreadyExists = equipmentRequirements.Any(requirement =>
            requirement.EquipmentId == equipmentId
            && requirement.GroupKey == normalizedGroupKey
            && requirement.Kind == kind);

        if (alreadyExists)
        {
            return;
        }

        equipmentRequirements.Add(
            MovementEquipmentRequirement.New(
                Id,
                equipmentId,
                normalizedGroupKey,
                kind));

        MarkUpdated(changedBy);
    }

    public void RemoveEquipmentRequirement(
        EquipmentId equipmentId,
        string groupKey,
        EquipmentRequirementKind kind,
        User? changedBy = null)
    {
        var normalizedGroupKey = FormatingUtilities.NormalizeEquipmentGroupKey(groupKey);

        var requirement = equipmentRequirements
            .FirstOrDefault(requirement =>
                requirement.EquipmentId == equipmentId
                && requirement.GroupKey == normalizedGroupKey
                && requirement.Kind == kind);

        if (requirement is null)
        {
            return;
        }

        equipmentRequirements.Remove(requirement);

        MarkUpdated(changedBy);
    }

    private bool ReplaceEquipments(
        IReadOnlyCollection<MovementEquipmentRequirement> updatedEquipments)
    {
        var currentEquipmentRequirements = equipmentRequirements
            .Select(CreateEquipmentRequirementKey)
            .ToHashSet();

        var updatedEquipmentRequirements = updatedEquipments
            .Select(CreateEquipmentRequirementKey)
            .ToHashSet();

        if (currentEquipmentRequirements.SetEquals(updatedEquipmentRequirements))
        {
            return false;
        }

        equipmentRequirements.Clear();

        foreach (var updatedEquipment in updatedEquipments)
        {
            equipmentRequirements.Add(
                MovementEquipmentRequirement.New(
                    Id,
                    updatedEquipment.EquipmentId,
                    updatedEquipment.GroupKey,
                    updatedEquipment.Kind));
        }

        return true;
    }

    private static EquipmentRequirementKey CreateEquipmentRequirementKey(
        MovementEquipmentRequirement requirement)
    {
        return new EquipmentRequirementKey(
            requirement.EquipmentId,
            requirement.GroupKey,
            requirement.Kind);
    }

    private readonly record struct EquipmentRequirementKey(
        EquipmentId EquipmentId,
        string GroupKey,
        EquipmentRequirementKind Kind);
}
