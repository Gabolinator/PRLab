using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.User;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class UserUpdateMapper
{
    public static partial UserUpdate ToUpdate(UserPutDTO payload);

    // A self-service request cannot set the user's role.
    [MapperIgnoreTarget(nameof(UserUpdate.Role))]
    public static partial UserUpdate ToUpdate(CurrentUserPutDTO payload);

}