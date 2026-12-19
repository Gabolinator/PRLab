using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;
using PRLab.Tests.InfrastructureTests;
using Client = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class MovementCategoryApiTests
{
    [Fact]
    public async Task ManagementCrud_ThroughGeneratedClient_ShouldPersistAndEnforceDeletionConstraints()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Owner", UserRole.User);
        var other = User.New("Other", UserRole.User);
        var forbidden = MovementCategory.NewUserCreated("Other category", "Description", BaseMovementCategory.Hybrid, other, VisibilityScope.Public);
        database.Db.AddRange(owner, other, forbidden);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(MovementCategoryController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSwagger();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        builder.Services.AddSingleton(Options.Create(new DevAuthenticationOptions { UserId = owner.Id.Value }));
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementMovementCategoriesClient(http);
        var payload = new Client.MovementCategoryPostDTO
        {
            Name = "Strength", BaseCategory = Client.BaseMovementCategory.Resistance,
            Visibility = Client.VisibilityScope.Private, Description = new() { Content = "Strength training" }
        };
        var created = await client.CreateMovementCategoryAsync(payload);
        created.Name.Should().Be(payload.Name);
        created.Visibility.Should().Be(payload.Visibility);
        (await client.GetMovementCategoryAsync(created.Id)).Description.Content.Should().Be("Strength training");
        (await client.GetMovementCategoryByNameAsync("Strength")).Id.Should().Be(created.Id);
        (await client.GetAllMovementCategoriesAsync(null, Client.BaseMovementCategory.Resistance)).Should().ContainSingle().Which.Id.Should().Be(created.Id);
        var duplicate = await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.CreateMovementCategoryAsync(payload));
        duplicate.StatusCode.Should().Be(409);

        database.Db.ChangeTracker.Clear();
        var updated = await client.UpdateMovementCategoryAsync(created.Id, new Client.MovementCategoryPutDTO
        {
            Name = "Strength and mobility", BaseMovementCategory = Client.BaseMovementCategory.Hybrid,
            Description = new() { Content = "Updated description" }
        });
        updated.Name.Should().Be("Strength and mobility");
        updated.BaseCategory.Should().Be(Client.BaseMovementCategory.Hybrid);
        updated.Visibility.Should().Be(Client.VisibilityScope.Private);
        database.Db.ChangeTracker.Clear();
        var id = MovementCategoryId.FromGuid(created.Id);
        var persisted = (await database.Db.MovementCategories.FindAsync(id))!;
        persisted.Audit.UpdatedBy.Should().Be(owner.Id);

        var movement = Movement.NewUserCreated("Dependent movement", id, "Description", owner,
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        database.Db.Add(movement);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.DeleteMovementCategoryAsync(created.Id))).StatusCode.Should().Be(409);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.DeleteMovementCategoryAsync(forbidden.Id.Value))).StatusCode.Should().Be(403);

        var free = await client.CreateMovementCategoryAsync(new Client.MovementCategoryPostDTO
        {
            Name = "Unreferenced category", BaseCategory = Client.BaseMovementCategory.Mobility, Visibility = Client.VisibilityScope.Public
        });
        await client.DeleteMovementCategoryAsync(free.Id);
        database.Db.ChangeTracker.Clear();
        var deleted = (await database.Db.MovementCategories.FindAsync(MovementCategoryId.FromGuid(free.Id)))!;
        deleted.Audit.IsDeleted.Should().BeTrue();
        deleted.Audit.DeletedBy.Should().Be(owner.Id);
        (await client.GetAllMovementCategoriesAsync()).Should().NotContain(item => item.Id == free.Id);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.GetMovementCategoryAsync(free.Id))).StatusCode.Should().Be(404);
    }
}
