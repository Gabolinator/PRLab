using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.WorkoutValue;

public sealed partial record WorkoutBlockSegment
{
    public void AddStep(WorkoutBlockSegmentStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var updatedStep = step.ApplyDefaultRestAfterStep(RestAfterStep);

        steps.Add(updatedStep);

        ResequenceSteps();
    }

    public void AddStepAt(
        int atStepSequence,
        WorkoutBlockSegmentStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        ValidateStepSequenceOrThrow(atStepSequence);

        var updatedStep = step
            .ApplyDefaultRestAfterStep(RestAfterStep)
            .WithSequence(atStepSequence);

        ShiftStepsFromSequence(atStepSequence);

        steps.Add(updatedStep);

        ResequenceSteps();
    }

    public void AddFirst(WorkoutBlockSegmentStep step)
    {
        AddStepAt(1, step);
    }

    public void AddLast(WorkoutBlockSegmentStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var updatedStep = step
            .ApplyDefaultRestAfterStep(RestAfterStep)
            .WithSequence(GetNextStepSequence());

        steps.Add(updatedStep);

        ResequenceSteps();
    }

    public void RemoveStep(WorkoutBlockSegmentStepId stepId)
    {
        var step = steps.FirstOrDefault(existingStep => existingStep.Id == stepId);

        if (step is null)
        {
            return;
        }

        steps.Remove(step);
        ResequenceSteps();
    }

    private int GetNextStepSequence()
    {
        if (steps.Count == 0)
        {
            return 1;
        }

        return steps.Max(step => step.Sequence) + 1;
    }

    private static void ValidateStepSequenceOrThrow(int sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentException("Step sequence must be greater than zero.", nameof(sequence));
        }
    }

    private void ShiftStepsFromSequence(int sequence)
    {
        foreach (var step in steps
                     .Where(existingStep => existingStep.Sequence >= sequence)
                     .OrderByDescending(existingStep => existingStep.Sequence)
                     .ToList())
        {
            var index = steps.IndexOf(step);
            steps[index] = step.WithSequence(step.Sequence + 1);
        }
    }

    private void ResequenceSteps()
    {
        var orderedSteps = steps
            .OrderBy(step => step.Sequence)
            .ToList();

        for (var index = 0; index < orderedSteps.Count; index++)
        {
            orderedSteps[index] = orderedSteps[index] with
            {
                Sequence = index + 1
            };
        }

        steps.Clear();
        steps.AddRange(orderedSteps);
    }
}
