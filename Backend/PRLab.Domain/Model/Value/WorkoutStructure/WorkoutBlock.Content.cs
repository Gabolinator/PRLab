using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Domain.Model.Value.WorkoutStructure;

public sealed partial record WorkoutBlock
{
    public void ApplyContent(WorkoutBlock replacement, User? changedBy)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        if (Id != replacement.Id)
        {
            throw new ArgumentException("Block replacement must retain its identity.", nameof(replacement));
        }

        Rename(replacement.Name, changedBy);
        ChangeBlockType(replacement.BlockType, changedBy);
        ChangeRepeatPrescription(replacement.BlockRepeatPrescription, changedBy);
        UpdateVisibility(replacement.Visibility, changedBy);

        var existing = segments.ToDictionary(segment => segment.Id);
        var updated = new List<WorkoutBlockSegment>();
        foreach (var segment in replacement.Segments)
        {
            if (existing.TryGetValue(segment.Id, out var tracked))
            {
                tracked.ApplyContent(segment);
                updated.Add(tracked);
            }
            else
            {
                updated.Add(segment);
            }
        }

        segments.Clear();
        segments.AddRange(updated);
        MarkUpdated(changedBy);
    }
}
