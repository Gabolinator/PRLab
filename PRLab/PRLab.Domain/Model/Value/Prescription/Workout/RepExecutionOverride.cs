using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Domain.Model.Value.Prescription.Workout;

public sealed record RepExecutionOverride
{
    public ExerciseStepsId ExerciseStepId { get; private set; }
    public RepExecutionDetails ExecutionDetails { get; private set; } = null!;

    private RepExecutionOverride() { }

    [JsonConstructor]
    public RepExecutionOverride(ExerciseStepsId exerciseStepId, RepExecutionDetails executionDetails)
    {
        DomainGuard.NotEmptyId(exerciseStepId.Value, nameof(exerciseStepId));
        ArgumentNullException.ThrowIfNull(executionDetails);
        if (executionDetails.IsEmpty())
        {
            throw new ArgumentException("An execution override requires at least one execution instruction.", nameof(executionDetails));
        }

        ExerciseStepId = exerciseStepId;
        ExecutionDetails = executionDetails.Copy();
    }
}
