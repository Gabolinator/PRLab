using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.Prescription.Workout;

public sealed record WorkoutAssistanceOverride
{
    private readonly List<AssistanceConfiguration> configurations = [];

    public ExerciseStepsId ExerciseStepId { get; private set; }
    public IReadOnlyList<AssistanceConfiguration> Configurations =>
        Array.AsReadOnly(AssistanceConfiguration.Order(configurations).ToArray());

    private WorkoutAssistanceOverride() { }

    [JsonConstructor]
    public WorkoutAssistanceOverride(ExerciseStepsId exerciseStepId, IReadOnlyList<AssistanceConfiguration> configurations)
    {
        DomainGuard.NotEmptyId(exerciseStepId.Value, nameof(exerciseStepId));
        ExerciseStepId = exerciseStepId;
        this.configurations.AddRange(AssistanceConfiguration.CopyConfigurations(configurations));
    }

    public bool Equals(WorkoutAssistanceOverride? other) =>
        other is not null && ExerciseStepId == other.ExerciseStepId && Configurations.SequenceEqual(other.Configurations);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ExerciseStepId);
        foreach (var configuration in Configurations)
        {
            hash.Add(configuration);
        }

        return hash.ToHashCode();
    }
}
