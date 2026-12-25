using Microsoft.Extensions.Options;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.UserServices.Authentication;

namespace PRLab.Infrastructure.UserServices;

public sealed class DevelopmentUserInitializer(
    IUserRepository userRepository,
    IOptions<DevAuthenticationOptions> options)
{
    public async Task EnsureCreatedAsync(
        CancellationToken ct = default)
    {
        var userId = UserId.FromGuid(
            options.Value.UserId ?? PredefinedUsers.Development.Id);

        var existingUser = await userRepository.GetForUpdateAsync(userId, ct);
        if (existingUser is not null)
        {
            if (existingUser.Role != UserRole.Admin)
            {
                existingUser.ChangeRole(UserRole.Admin);
                await userRepository.UpdateAsync(existingUser, ct);
            }

            return;
        }

        var user = PredefinedUsers.Development.Create(
            options.Value.UserId,
            options.Value.UserName,
            UserRole.Admin);

        await userRepository.CreateAsync(user, ct);
    }
}
