using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private HashSet<MuscleId> MuscleIDs => Muscles
        .Select(movementMuscle => movementMuscle.MuscleId)
        .ToHashSet();

    private HashSet<MuscleId> PrimaryMuscleIDs => Muscles
        .Where(movementMuscle => movementMuscle.Role == MuscleRole.Primary)
        .Select(movementMuscle => movementMuscle.MuscleId)
        .ToHashSet();

    private HashSet<MuscleId> SecondaryMuscleIDs => Muscles
        .Where(movementMuscle => movementMuscle.Role == MuscleRole.Secondary)
        .Select(movementMuscle => movementMuscle.MuscleId)
        .ToHashSet();

    public void AddPrimaryMuscle(MuscleId muscleId, User? changedBy = null)
    {
        AddMuscle(
            muscleId,
            MuscleRole.Primary,
            changedBy
        );
    }

    public void AddSecondaryMuscle(MuscleId muscleId, User? changedBy = null)
    {
        AddMuscle(
            muscleId,
            MuscleRole.Secondary,
            changedBy
        );
    }

    public void AddMuscle(
        MuscleId muscleId,
        MuscleRole role,
        User? changedBy = null)
    {
        if (MuscleIDs.Contains(muscleId))
        {
            return;
        }

        muscles.Add(
            MovementMuscle.New(
                Id,
                muscleId,
                role
            )
        );

        MarkUpdated(changedBy);
    }

    public void ChangeMuscleRole(
        MuscleId muscleId,
        MuscleRole role,
        User? changedBy = null)
    {
        if (!MuscleIDs.Contains(muscleId))
        {
            return;
        }

        var movementMuscle = muscles
            .FirstOrDefault(movementMuscle => movementMuscle.MuscleId == muscleId);

        if (movementMuscle is null)
        {
            return;
        }

        muscles.Remove(movementMuscle);

        muscles.Add(
            MovementMuscle.New(
                Id,
                muscleId,
                role
            )
        );

        MarkUpdated(changedBy);
    }

    public void RemoveMuscle(MuscleId muscleId, User? changedBy = null)
    {
        if (!MuscleIDs.Contains(muscleId))
        {
            return;
        }

        var movementMuscle = muscles
            .FirstOrDefault(movementMuscle => movementMuscle.MuscleId == muscleId);

        if (movementMuscle is null)
        {
            return;
        }

        muscles.Remove(movementMuscle);

        MarkUpdated(changedBy);
    }

    private bool ReplaceMuscles(IReadOnlyCollection<MovementMuscle> updatedMuscles)
    {
        var hasSameMuscles = Muscles.Count == updatedMuscles.Count
                             && Muscles.All(movementMuscle => updatedMuscles.Any(updatedMuscle =>
                                 updatedMuscle.MuscleId == movementMuscle.MuscleId
                                 && updatedMuscle.Role == movementMuscle.Role));

        if (hasSameMuscles)
        {
            return false;
        }

        muscles.Clear();

        foreach (var updatedMuscle in updatedMuscles)
        {
            muscles.Add(
                MovementMuscle.New(
                    Id,
                    updatedMuscle.MuscleId,
                    updatedMuscle.Role)
            );
        }

        return true;
    }
}
