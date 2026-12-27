using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Domain.Policies;

public static class ExerciseLateralityResolver
{
    public static LateralityExecution? Resolve(Exercise exercise, ExerciseSteps step, WorkoutStepPrescription? prescription)
    {
        if (exercise.Steps.Count != 1)
        {
            return step.SideExecution;
        }

        if (prescription?.SideExecution is { } explicitExecution)
        {
            return explicitExecution;
        }

        return ValidateScope(prescription?.WorkTarget ?? step.Target, step.SideExecution);
    }

    public static void ValidatePrescription(Exercise exercise, WorkoutStepPrescription? prescription)
    {
        if (exercise.Steps.Count == 1)
        {
            Resolve(exercise, exercise.Steps.Single(), prescription);
        }
    }

    internal static LateralityExecution? ValidateScope(WorkTarget target, LateralityExecution? sideExecution) =>
        WorkoutStepPrescription.ValidateLateralityExecution(target, sideExecution);

    public static LateralityExecution? Validate(WorkTarget target, LateralityExecution? sideExecution, MovementId movementId, Movement? movement)
    {
        ValidateScope(target, sideExecution);
        if (sideExecution is null or LateralityExecution.NotApplicable)
        {
            return sideExecution;
        }

        if (movement is null || movement.Id != movementId)
        {
            throw new ArgumentException("The movement is required to validate side execution.", nameof(movement));
        }

        if (movement.Laterality is not (MovementLaterality.Unilateral or MovementLaterality.Alternating))
        {
            throw new ArgumentException("Side-specific execution requires a movement that can be performed on individual sides.", nameof(sideExecution));
        }

        return sideExecution;
    }
}
