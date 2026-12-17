using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Muscle;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class MuscleUpdateMapper
{
    public static MuscleUpdate ToUpdate(
        MusclePutDTO payload,
        User? currentUser)
    {
        ArgumentNullException.ThrowIfNull(payload);

        // Preserve the existing validation when a description is omitted.
        return MapUpdate(
            payload,
            DescriptionUpdateMapper.ToUpdate(payload.Description!),
            currentUser);
    }

    [MapperIgnoreSource(nameof(MusclePutDTO.Description))]
    [MapValue(nameof(MuscleUpdate.LatinNameWasProvided), true)]
    private static partial MuscleUpdate MapUpdate(
        MusclePutDTO payload,
        DescriptionUpdate descriptionUpdate,
        User? updatedBy);
}
