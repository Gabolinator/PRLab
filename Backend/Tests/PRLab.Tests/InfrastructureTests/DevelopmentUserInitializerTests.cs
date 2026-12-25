using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Repositories;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;

namespace PRLab.Tests.InfrastructureTests;

public sealed class DevelopmentUserInitializerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConfiguredDevelopmentUserIsAdministratorAndOtherUsersKeepTheirRoles(bool alreadyExists)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var configuredId = Guid.NewGuid();
        var other = User.New("Other user");
        database.Db.Users.Add(other);
        if (alreadyExists)
        {
            database.Db.Users.Add(PredefinedUsers.Development.Create(configuredId, "Existing name", UserRole.Coach));
        }

        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var repository = new UserRepository(database.Db);
        var options = Options.Create(new DevAuthenticationOptions { UserId = configuredId, UserName = "Configured name" });
        var initializer = new DevelopmentUserInitializer(repository, options);
        await initializer.EnsureCreatedAsync();
        await initializer.EnsureCreatedAsync();
        database.Db.ChangeTracker.Clear();

        var currentUser = await new DevCurrentUserService(repository, options).GetRequiredCurrentUserAsync();
        currentUser.Id.Value.Should().Be(configuredId);
        currentUser.Role.Should().Be(UserRole.Admin);
        currentUser.Name.Should().Be(alreadyExists ? "Existing name" : "Configured name");
        (await database.Db.Users.CountAsync()).Should().Be(2);
        (await repository.GetByIdAsync(other.Id, default))!.Role.Should().Be(UserRole.User);
    }
}
