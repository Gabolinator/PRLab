using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Workout
{
    public void AddBlock(
        WorkoutBlockAssignment block,
        User? changedBy = null,
        int? atSequence = null)
    {
        ArgumentNullException.ThrowIfNull(block);

        var targetSequence = NormalizeInsertSequence(atSequence ?? block.Sequence);

        ShiftBlocksFromSequence(targetSequence);

        block.ChangeSequence(targetSequence);

        blocks.Add(block);

        MarkUpdated(changedBy);
    }

    public void RemoveBlock(
        WorkoutBlockAssignmentId blockAssignmentId,
        User? changedBy = null)
    {
        var block = blocks
            .FirstOrDefault(existingBlock => existingBlock.Id == blockAssignmentId);

        if (block is null)
        {
            return;
        }

        blocks.Remove(block);
        ResequenceBlocks();
        MarkUpdated(changedBy);
    }

    public void MoveBlock(
        WorkoutBlockAssignmentId blockAssignmentId,
        int newSequence,
        User? changedBy = null)
    {
        if (newSequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.", nameof(newSequence));
        }

        var block = blocks
            .FirstOrDefault(existingBlock => existingBlock.Id == blockAssignmentId);

        if (block is null)
        {
            return;
        }

        var ordered = Blocks.ToList();
        ordered.Remove(block);
        ordered.Insert(Math.Min(newSequence - 1, ordered.Count), block);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].ChangeSequence(index + 1);
        }

        MarkUpdated(changedBy);
    }

    private int GetNextSequence()
    {
        if (blocks.Count == 0)
        {
            return 1;
        }

        return blocks.Max(block => block.Sequence) + 1;
    }

    private int NormalizeInsertSequence(int? atSequence)
    {
        var nextSequence = GetNextSequence();

        if (atSequence is null)
        {
            return nextSequence;
        }

        if (atSequence <= 0)
        {
            throw new ArgumentException(
                "Block sequence must be greater than zero.",
                nameof(atSequence));
        }

        if (atSequence > blocks.Count)
        {
            return nextSequence;
        }

        return atSequence.Value;
    }

    private void ShiftBlocksFromSequence(int sequence)
    {
        foreach (var block in blocks
                     .Where(existingBlock => existingBlock.Sequence >= sequence)
                     .OrderByDescending(existingBlock => existingBlock.Sequence))
        {
            block.ChangeSequence(block.Sequence + 1);
        }
    }

    private void ResequenceBlocks()
    {
        var orderedBlocks = blocks
            .OrderBy(block => block.Sequence)
            .ToList();

        for (var index = 0; index < orderedBlocks.Count; index++)
        {
            orderedBlocks[index].ChangeSequence(index + 1);
        }
    }

    private void ReplaceBlocks(
        IReadOnlyCollection<WorkoutBlockAssignmentUpdate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);

        ValidateBlockUpdates(updates);

        var current = blocks.ToDictionary(block => block.Id);
        var ids = updates.Where(update => update.Id.HasValue).Select(update => update.Id!.Value).ToArray();
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !current.ContainsKey(id)))
        {
            throw new ArgumentException("Block assignments must be unique and belong to this workout.", nameof(updates));
        }

        var replacements = new List<WorkoutBlockAssignment>();
        foreach (var update in updates.OrderBy(block => block.Sequence))
        {
            var assignment = update.Id is { } id ? current[id] : WorkoutBlockAssignment.New(Id, update.WorkoutBlock, update.Sequence);
            assignment.ChangeBlock(update.WorkoutBlock);
            assignment.ChangeSequence(replacements.Count + 1);
            replacements.Add(assignment);
        }

        blocks.Clear();
        blocks.AddRange(replacements);
    }

    private static void ValidateBlockUpdates(
        IReadOnlyCollection<WorkoutBlockAssignmentUpdate> updates)
    {
        foreach (var update in updates)
        {
            ArgumentNullException.ThrowIfNull(update);
            ArgumentNullException.ThrowIfNull(update.WorkoutBlock);

            if (update.Sequence < 1)
            {
                throw new ArgumentException(
                    "Workout block assignment sequence must be greater than zero.",
                    nameof(updates));
            }
        }

        var duplicateSequences = updates
            .GroupBy(update => update.Sequence)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateSequences.Count > 0)
        {
            throw new ArgumentException(
                $"Workout block assignment sequence contains duplicate value(s): {string.Join(", ", duplicateSequences)}.",
                nameof(updates));
        }
    }
}
