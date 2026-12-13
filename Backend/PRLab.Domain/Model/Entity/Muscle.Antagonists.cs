using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Muscle
{
    private HashSet<MuscleId> AntagonistIDs => Antagonists
        .Select(antagonist => antagonist.AntagonistMuscleId)
        .ToHashSet();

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
