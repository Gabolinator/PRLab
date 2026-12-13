using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value;

public sealed record EquipmentConfigurationOverride
{
    public ExerciseStepsId? ExerciseStepId { get; private set; }
    public EquipmentConfiguration Configuration { get; private set; } = null!;

    private EquipmentConfigurationOverride() { }

    [JsonConstructor]
    public EquipmentConfigurationOverride(EquipmentConfiguration configuration, ExerciseStepsId? exerciseStepId = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (exerciseStepId is { } stepId && stepId.Value == Guid.Empty)
        {
            throw new ArgumentException("Exercise step identity cannot be empty.", nameof(exerciseStepId));
        }

        if (configuration.IsQuantityFixed)
        {
            throw new ArgumentException("Only an exercise definition can fix equipment quantity.", nameof(configuration));
        }

        Configuration = configuration;
        ExerciseStepId = exerciseStepId;
    }
}
