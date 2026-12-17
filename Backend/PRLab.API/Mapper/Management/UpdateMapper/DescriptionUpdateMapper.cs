using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class DescriptionUpdateMapper
{
    [UserMapping]
    public static DescriptionUpdate ToUpdate(DescriptionPutDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return MapUpdate(payload);
    }

    // A standalone description request carries content and language only.
    [MapperIgnoreTarget(nameof(DescriptionUpdate.UpdatedBy))]
    [UserMapping(Default = false)]
    private static partial DescriptionUpdate MapUpdate(DescriptionPutDTO payload);
}
