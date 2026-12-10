using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Policies;

public static class ExerciseExecutionResolver
{
    public static void Validate(Exercise exercise, IReadOnlyList<RepExecutionOverride> overrides)
    {
        foreach (var item in overrides)
        {
            var step = exercise.Steps.FirstOrDefault(candidate => candidate.Id == item.ExerciseStepId) ??
                throw new ArgumentException($"Exercise step '{item.ExerciseStepId}' does not belong to '{exercise.Name}'.");
            Resolve(step, item);
        }
    }

    public static RepExecutionDetails Resolve(ExerciseSteps step, RepExecutionOverride? executionOverride)
    {
        if (executionOverride is null)
        {
            return step.ExecutionDetails;
        }

        if (step.Id != executionOverride.ExerciseStepId)
        {
            throw new ArgumentException("The execution override targets a different exercise step.", nameof(executionOverride));
        }

        var intrinsic = step.ExecutionDetails;
        var replacement = executionOverride.ExecutionDetails;
        var positions = intrinsic.PositionExecutions.ToDictionary(position => position.PositionId);
        foreach (var position in replacement.PositionExecutions)
        {
            positions[position.PositionId] = position;
        }

        var effective = RepExecutionDetails.New(
            replacement.Eccentric ?? intrinsic.Eccentric,
            replacement.Concentric ?? intrinsic.Concentric,
            positions.Values,
            replacement.Intent ?? intrinsic.Intent);
        effective.ValidateForMovement(step.MovementId, step.Movement);
        return effective;
    }
}
