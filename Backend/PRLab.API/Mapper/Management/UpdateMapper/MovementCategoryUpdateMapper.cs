using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.MovementCategory;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(DescriptionUpdateMapper))]
public static partial class MovementCategoryUpdateMapper
{
    public static MovementCategoryUpdate ToUpdate(
        MovementCategoryPutDTO payload,
        User? updatedBy = null)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return MapUpdate(payload, updatedBy);
    }

    private static partial MovementCategoryUpdate MapUpdate(MovementCategoryPutDTO payload, User? updatedBy);
}
