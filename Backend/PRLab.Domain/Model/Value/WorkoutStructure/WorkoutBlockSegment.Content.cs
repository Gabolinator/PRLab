namespace PRLab.Domain.Model.Value.WorkoutValue;

public sealed partial record WorkoutBlockSegment
{
    internal void ApplyContent(WorkoutBlockSegment replacement)
    {
        if (Id != replacement.Id || WorkoutBlockId != replacement.WorkoutBlockId)
        {
            throw new ArgumentException("Segment replacement must retain its identity and parent.", nameof(replacement));
        }

        Name = replacement.Name;
        Sequence = replacement.Sequence;
        WorkMode = replacement.WorkMode;
        if (Intent != replacement.Intent) Intent = replacement.Intent;
        ScoreType = replacement.ScoreType;
        if (TimeConstraint != replacement.TimeConstraint) TimeConstraint = replacement.TimeConstraint;
        if (IntervalPrescription != replacement.IntervalPrescription) IntervalPrescription = replacement.IntervalPrescription;
        if (EstimatedSegmentDuration != replacement.EstimatedSegmentDuration) EstimatedSegmentDuration = replacement.EstimatedSegmentDuration;
        if (RestAfterStep != replacement.RestAfterStep) RestAfterStep = replacement.RestAfterStep;
        if (RestAfterSegment != replacement.RestAfterSegment) RestAfterSegment = replacement.RestAfterSegment;

        var existing = steps.ToDictionary(step => step.Id);
        var updated = new List<WorkoutBlockSegmentStep>();
        foreach (var step in replacement.Steps)
        {
            if (existing.TryGetValue(step.Id, out var tracked))
            {
                tracked.ApplyContent(step);
                updated.Add(tracked);
            }
            else
            {
                updated.Add(step);
            }
        }

        steps.Clear();
        steps.AddRange(updated);
    }
}
