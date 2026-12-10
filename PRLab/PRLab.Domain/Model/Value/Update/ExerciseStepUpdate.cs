using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Domain.Model.Value.Update;

public sealed class ExerciseStepUpdate
{
    public ExerciseStepsId? Id { get; init; }

    public IReadOnlyCollection<EquipmentConfiguration>? EquipmentConfigurations { get; init; }

    public IReadOnlyCollection<AssistanceConfiguration>? AssistanceConfigurations { get; init; }

    public MovementId MovementId { get; init; }

    public int Sequence { get; init; }

    public WorkTarget Target { get; init; } = null!;

    public LoadTarget? LoadTarget { get; init; }

    public RestTarget? RestBetweenReps { get; init; }

    public RestTarget? TransitionAfterStep { get; init; }

    public RepExecutionDetails? ExecutionDetails { get; init; }

    public bool WasExecutionDetailsProvided { get; init; }

    public static ExerciseStepUpdate FromExerciseStep(ExerciseSteps exerciseSteps, bool preserveIdentity = true)
    {
        ArgumentNullException.ThrowIfNull(exerciseSteps);

        return new ExerciseStepUpdate
        {
            Id = preserveIdentity ? exerciseSteps.Id : null,
            EquipmentConfigurations = preserveIdentity || exerciseSteps.EquipmentConfigurationsSpecified
                ? exerciseSteps.EquipmentConfigurations
                : null,
            AssistanceConfigurations = preserveIdentity || exerciseSteps.AssistanceConfigurationsSpecified
                ? exerciseSteps.AssistanceConfigurations
                : null,
            MovementId = exerciseSteps.MovementId,
            Sequence = exerciseSteps.Sequence,
            Target = exerciseSteps.Target,
            LoadTarget = exerciseSteps.LoadTarget,
            RestBetweenReps = exerciseSteps.RestBetweenReps,
            TransitionAfterStep = exerciseSteps.TransitionAfterStep,
            ExecutionDetails = exerciseSteps.ExecutionDetails,
            WasExecutionDetailsProvided = true
        };
    }
}
