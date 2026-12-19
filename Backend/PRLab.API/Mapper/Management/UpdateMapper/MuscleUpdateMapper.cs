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

        return MapUpdate(
            payload,
            payload.Description is null ? null : DescriptionUpdateMapper.ToUpdate(payload.Description),
            currentUser);
    }

    [MapperIgnoreSource(nameof(MusclePutDTO.Description))]
    [MapperIgnoreSource(nameof(MusclePutDTO.Functions))]
    [MapperIgnoreSource(nameof(MusclePutDTO.AntagonistIds))]
    [MapValue(nameof(MuscleUpdate.LatinNameWasProvided), true)]
    private static partial MuscleUpdate MapUpdate(
        MusclePutDTO payload,
        DescriptionUpdate? descriptionUpdate,
        User? updatedBy);
}
