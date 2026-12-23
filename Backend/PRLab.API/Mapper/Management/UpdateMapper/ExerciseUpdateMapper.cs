using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
[UseStaticMapper(typeof(ExerciseMapper))]
public static partial class ExerciseUpdateMapper
{
    public static ExerciseUpdate ToUpdate(ExercisePutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (payload.Blocks?.Any(step => step is null || step.Target is null) == true)
        {
            throw new ArgumentException("Each exercise step must define a work target.", nameof(payload));
        }

        var steps = payload.Blocks?.Select(MapStepUpdate).ToArray();
        return MapUpdate(payload, steps);
    }

    [MapperIgnoreSource(nameof(ExercisePutDTO.Blocks))]
    [MapperIgnoreTarget(nameof(ExerciseUpdate.UpdatedBy))]
    private static partial ExerciseUpdate MapUpdate(
        ExercisePutDTO payload,
        IReadOnlyCollection<ExerciseStepUpdate>? steps);

    private static partial ExerciseStepUpdate MapStepUpdate(ExerciseStepPutDTO payload);
}
