using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.Domain.Model.Value;
using PRLab.API.DTO.Management.User;
using PRLab.Domain.Model.Entity;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class UserMapper
{
    public static UserGetDTO ToGetDTO(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return MapResponse(user);
    }

    public static IReadOnlyList<UserGetDTO> ToGetDTOs(
        IReadOnlyCollection<User> users)
    {
        ArgumentNullException.ThrowIfNull(users);

        return users
            .Select(ToGetDTO)
            .ToList();
    }

    public static UserSummaryDTO ToSummaryDTO(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return MapSummary(user);
    }

    public static User ToEntity(UserPostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return User.New(
            payload.Name,
            payload.Role);
    }

    [MapProperty(nameof(User.Audit) + "." + nameof(AuditInfo.CreatedAt), nameof(UserGetDTO.CreatedAtUtc))]
    private static partial UserGetDTO MapResponse(User user);

    private static partial UserSummaryDTO MapSummary(User user);
}
