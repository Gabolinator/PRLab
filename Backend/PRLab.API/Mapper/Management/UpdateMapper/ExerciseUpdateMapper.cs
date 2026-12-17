using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.Domain.Model.Value;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
[UseStaticMapper(typeof(ExerciseMapper))]
public static partial class ExerciseUpdateMapper
{
    public static ExerciseUpdate ToUpdate(
        Exercise exercise,
        ExercisePutDTO payload,
        User? activeUser = null)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(payload);

        var steps =
            payload.Blocks?
                .OrderBy(block => block.Sequence)
                .Select(MapStepUpdate)
                .ToList();

        return MapUpdate(payload, steps, activeUser);
    }

    [MapperIgnoreSource(nameof(ExercisePutDTO.Blocks))]
    private static partial ExerciseUpdate MapUpdate(
        ExercisePutDTO payload,
        IReadOnlyCollection<ExerciseStepUpdate>? steps,
        User? updatedBy);

    [MapProperty(nameof(ExerciseStepPutDTO.EquipmentConfigurations), nameof(ExerciseStepUpdate.EquipmentConfigurations), Use = nameof(MapEquipmentConfigurations))]
    private static partial ExerciseStepUpdate MapStepUpdate(ExerciseStepPutDTO payload);

    private static IReadOnlyCollection<EquipmentConfiguration>? MapEquipmentConfigurations(
        IReadOnlyList<EquipmentConfigurationDTO>? configurations) =>
        configurations?.Select(configuration => configuration.ToDomain()).ToArray();

}
