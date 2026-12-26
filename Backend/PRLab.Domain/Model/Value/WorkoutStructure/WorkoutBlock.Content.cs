using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Domain.Model.Value.WorkoutStructure;

public sealed partial record WorkoutBlock
{
    public static WorkoutBlock NewInline(Workout workout, string name,
        PRLab.Domain.Model.Value.Enum.Workout.WorkoutBlockType blockType,
        PRLab.Domain.Model.Value.Prescription.Workout.BlockRepeatPrescription repeat,
        User? createdBy, WorkoutBlockId? id = null) =>
        new(id ?? WorkoutBlockId.New(), name, blockType, repeat, AuditInfo.New(createdBy),
            workout.Ownership with { }, workout.Visibility with { });

    public WorkoutBlock EmptyContentCopy() => new(Id, Name, BlockType, BlockRepeatPrescription,
        Audit, Ownership with { }, Visibility with { });

    public WorkoutBlock CloneWithContent(WorkoutBlock content, User? changedBy)
    {
        ArgumentNullException.ThrowIfNull(content);
        var repeat = content.BlockRepeatPrescription with
        {
            RestBetweenRepeats = content.BlockRepeatPrescription.RestBetweenRepeats is { } between ? between with { } : null,
            RestAfterBlock = content.BlockRepeatPrescription.RestAfterBlock is { } after ? after with { } : null,
            EstimatedRepeatDuration = content.BlockRepeatPrescription.EstimatedRepeatDuration is { } duration ? duration with { } : null
        };
        var clone = new WorkoutBlock(WorkoutBlockId.New(), content.Name, content.BlockType,
            repeat, AuditInfo.New(changedBy), Ownership with { }, Visibility with { });
        foreach (var segment in content.Segments)
        {
            var copy = WorkoutBlockSegment.NewWithId(WorkoutBlockSegmentId.New(), clone.Id,
                segment.Name, segment.Sequence, segment.WorkMode, WorkoutStructureCopy.CopyIntent(segment.Intent)!, segment.ScoreType,
                segment.TimeConstraint is { } time ? time with { } : null,
                segment.IntervalPrescription is { } interval ? new(interval.Duration, interval.Scope, interval.StartsOnClock) : null,
                segment.EstimatedSegmentDuration is { } segmentDuration ? segmentDuration with { } : null,
                segment.RestAfterStep is { } stepRest ? stepRest with { } : null,
                segment.RestAfterSegment is { } segmentRest ? segmentRest with { } : null);
            foreach (var step in segment.Steps)
            {
                copy.AddStep(step with
                {
                    Id = WorkoutBlockSegmentStepId.New(), SegmentId = copy.Id,
                    Prescription = step.Prescription is { } prescription ? WorkoutStructureCopy.CopyPrescription(prescription) : null,
                    Rest = step.Rest is { } rest ? rest with { } : null
                });
            }
            clone.AddSegment(copy);
        }
        return clone;
    }

    public void ApplyContent(WorkoutBlock replacement, User? changedBy, bool preserveVisibility = false)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        if (Id != replacement.Id)
        {
            throw new ArgumentException("Block replacement must retain its identity.", nameof(replacement));
        }

        Rename(replacement.Name, changedBy);
        ChangeBlockType(replacement.BlockType, changedBy);
        ChangeRepeatPrescription(replacement.BlockRepeatPrescription, changedBy);
        if (!preserveVisibility) UpdateVisibility(replacement.Visibility, changedBy);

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
