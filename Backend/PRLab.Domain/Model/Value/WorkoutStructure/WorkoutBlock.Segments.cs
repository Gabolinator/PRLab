using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Domain.Model.Value.WorkoutStructure;

public sealed partial record WorkoutBlock
{
    public void AddSegment(
        WorkoutBlockSegment segment,
        User? changedBy = null,
        int? atSequence = null)
    {
        ArgumentNullException.ThrowIfNull(segment);

        var targetSequence = NormalizeInsertSequence(atSequence ?? segment.Sequence);

        ShiftSegmentsFromSequence(targetSequence);

        segment.ChangeSequence(targetSequence);

        segments.Add(segment);

        MarkUpdated(changedBy);
    }

    public void RemoveSegment(
        WorkoutBlockSegmentId segmentId,
        User? changedBy = null)
    {
        var segment = segments
            .FirstOrDefault(existingSegment => existingSegment.Id == segmentId);

        if (segment is null)
        {
            return;
        }

        segments.Remove(segment);
        ResequenceSegments();
        MarkUpdated(changedBy);
    }

    public void MoveSegment(
        WorkoutBlockSegmentId segmentId,
        int newSequence,
        User? changedBy = null)
    {
        if (newSequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.", nameof(newSequence));
        }

        var segment = segments
            .FirstOrDefault(existingSegment => existingSegment.Id == segmentId);

        if (segment is null)
        {
            return;
        }

        var ordered = Segments.ToList();
        ordered.Remove(segment);
        ordered.Insert(Math.Min(newSequence - 1, ordered.Count), segment);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].ChangeSequence(index + 1);
        }

        MarkUpdated(changedBy);
    }

    private int GetNextSequence()
    {
        if (segments.Count == 0)
        {
            return 1;
        }

        return segments.Max(segment => segment.Sequence) + 1;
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
                "Segment sequence must be greater than zero.",
                nameof(atSequence));
        }

        if (atSequence > segments.Count)
        {
            return nextSequence;
        }

        return atSequence.Value;
    }

    private void ShiftSegmentsFromSequence(int sequence)
    {
        foreach (var segment in segments
                     .Where(existingSegment => existingSegment.Sequence >= sequence)
                     .OrderByDescending(existingSegment => existingSegment.Sequence))
        {
            segment.ChangeSequence(segment.Sequence + 1);
        }
    }

    private void ResequenceSegments()
    {
        var orderedSegments = segments
            .OrderBy(segment => segment.Sequence)
            .ToList();

        for (var index = 0; index < orderedSegments.Count; index++)
        {
            orderedSegments[index].ChangeSequence(index + 1);
        }
    }
}
