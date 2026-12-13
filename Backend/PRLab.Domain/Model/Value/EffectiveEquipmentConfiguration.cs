using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value;

public sealed record EffectiveEquipmentConfiguration(
    IReadOnlyList<EquipmentConfiguration> ExerciseWide,
    IReadOnlyList<EffectiveExerciseStepEquipment> Steps);

public sealed record EffectiveExerciseStepEquipment(
    ExerciseStepsId ExerciseStepId,
    IReadOnlyList<EquipmentConfiguration> Configurations,
    IReadOnlyList<IReadOnlyList<EquipmentId>> UnresolvedRequiredGroups);
