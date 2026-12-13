using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.User;

public sealed record UserSummaryDTO(
    UserId Id,
    string Name);