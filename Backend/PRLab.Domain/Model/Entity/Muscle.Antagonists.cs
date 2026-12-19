using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Muscle
{
    private HashSet<MuscleId> AntagonistIDs => Antagonists
        .Select(antagonist => antagonist.AntagonistMuscleId)
        .ToHashSet();

    public bool ReplaceAntagonists(IReadOnlyCollection<MuscleId> requestedIds, User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(requestedIds);
        if (requestedIds.Any(id => id.Value == Guid.Empty || id == Id))
        {
            throw new ArgumentException("Antagonist ids must be valid and cannot refer to the muscle itself.", nameof(requestedIds));
        }

        var current = AntagonistIDs;
        var requested = requestedIds.ToHashSet();
        if (current.SetEquals(requested))
        {
            return false;
        }

        foreach (var id in current.Except(requested))
        {
            RemoveAntagonist(id, changedBy);
        }

        foreach (var id in requested.Except(current))
        {
            AddAntagonist(id, changedBy);
        }

        return true;
    }

    public void AddAntagonist(
        MuscleId antagonistMuscleId,
        User? changedBy = null)
    {
        if (antagonistMuscleId == Id)
        {
            throw new ArgumentException("A muscle cannot be its own antagonist.");
        }

        if (AntagonistIDs.Contains(antagonistMuscleId))
        {
            return;
        }

        antagonists.Add(
            MuscleAntagonist.New(Id, antagonistMuscleId)
        );

        MarkUpdated(changedBy);
    }

    public void RemoveAntagonist(
        MuscleId antagonistMuscleId,
        User? changedBy = null)
    {
        if (!AntagonistIDs.Contains(antagonistMuscleId))
        {
            return;
        }

        var relation = antagonists
            .FirstOrDefault(antagonist => antagonist.AntagonistMuscleId == antagonistMuscleId);

        if (relation is null)
        {
            return;
        }

        antagonists.Remove(relation);
        MarkUpdated(changedBy);
    }
}
