using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.User;

public sealed record UserGetDTO(
    Guid Id,
    string Name,
    UserRole Role,
    DateTimeOffset CreatedAtUtc);