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
using PRLab.Domain.Model.Value.Enum.Anatomy;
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

public sealed class MovementManagementApiTests
{
    [Fact]
    public async Task Crud_ThroughGeneratedClient_ShouldPreserveRelationshipsAndEnforceDeletionDependencies()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Owner", UserRole.User);
        var other = User.New("Other owner", UserRole.User);
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var muscle = Muscle.New("Core", null, BodySection.UpperBody, Description.None());
        var equipment = Equipment.NewBuiltIn("Barbell", Description.None());
        var forbidden = Movement.NewUserCreated("Other movement", category.Id, "Fixture", other,
            WorkTargetType.Repetitions, MovementLaterality.Bilateral, visibilityScope: VisibilityScope.Public);
        database.Db.AddRange(owner, other, category, muscle, equipment, forbidden);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(MovementController).Assembly.GetName().Name,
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
        var client = new Client.ManagementMovementsClient(http);
        var invalidCategory = await Assert.ThrowsAsync<Client.ApiException<Client.ValidationProblemDetails>>(() =>
            client.CreateMovementAsync(new Client.MovementPostDTO
            {
                Name = "Invalid movement", MovementCategoryId = Guid.NewGuid(),
                DefaultWorkTargetType = Client.WorkTargetType.Repetitions, Visibility = Client.VisibilityScope.Private
            }));
        invalidCategory.StatusCode.Should().Be(400);
        invalidCategory.Result.Errors.Should().ContainKey("movementCategoryId");

        var created = await client.CreateMovementAsync(new Client.MovementPostDTO
        {
            Name = "Squat", MovementCategoryId = category.Id.Value, DefaultWorkTargetType = Client.WorkTargetType.Repetitions,
            Visibility = Client.VisibilityScope.Private, Descriptor = new() { Content = "Fixture" },
            AllowedWorkTargetTypes = [Client.WorkTargetType.Repetitions],
            AllowedLoadTargetTypes = [Client.LoadTargetType.ExternalLoad], Aliases = [" Squat alias "],
            EquipmentRequirements = [new() { GroupKey = "bar", Kind = Client.EquipmentRequirementKind.RequiredGroup, EquipmentIds = [equipment.Id.Value] }],
            Muscles = [new() { MuscleId = muscle.Id.Value, Role = Client.MuscleRole.Stabilizer }],
            Patterns = [Client.MovementPattern.Squat], PrimaryPattern = Client.MovementPattern.Squat,
            ExecutionPositions = [new() { Name = "Standing", PositionType = Client.MovementPositionType.Start | Client.MovementPositionType.End,
                SupportsPause = true }],
            DefaultExecutionPositions = [new() { Intent = Client.RepPositionExecutionIntent.Pause, PositionName = "Standing" }]
        });

        created.Category!.Id.Should().Be(category.Id.Value);
        created.StabilizerMuscles.Should().ContainSingle().Which.Id.Should().Be(muscle.Id.Value);
        created.EquipmentRequirements.Should().ContainSingle().Which.Options.Should().ContainSingle().Which.Id.Should().Be(equipment.Id.Value);
        created.Aliases.Should().Equal("Squat alias");
        created.AllowedLoadTargetTypes.Should().Equal(Client.LoadTargetType.ExternalLoad);
        created.ExecutionPositions.Should().ContainSingle().Which.PositionType.Should().Be(Client.MovementPositionType.Start | Client.MovementPositionType.End);
        database.Db.ChangeTracker.Clear();

        var change = new Client.MovementPutDTO
        {
            Name = created.Name, MovementCategoryId = category.Id.Value, DefaultWorkTargetType = Client.WorkTargetType.Repetitions,
            Laterality = Client.MovementLaterality.Unilateral, Aliases = [], AllowedLoadTargetTypes = []
        };
        change.ClearPrimaryPattern();
        var updated = await client.UpdateMovementAsync(created.Id, change);
        updated.Laterality.Should().Be(Client.MovementLaterality.Unilateral);
        updated.Aliases.Should().BeEmpty();
        updated.AllowedLoadTargetTypes.Should().BeEmpty();
        updated.PrimaryPattern.Should().BeNull();
        updated.Patterns.Should().Equal(Client.MovementPattern.Squat);
        updated.StabilizerMuscles.Should().ContainSingle();
        updated.EquipmentRequirements.Should().ContainSingle().Which.Options.Should().ContainSingle().Which.Id.Should().Be(equipment.Id.Value);
        database.Db.ChangeTracker.Clear();

        var variant = await client.CreateMovementAsync(new Client.MovementPostDTO
        {
            Name = "Variant", MovementCategoryId = category.Id.Value,
            DefaultWorkTargetType = Client.WorkTargetType.Repetitions, Visibility = Client.VisibilityScope.Private,
            VariantOfMovementId = created.Id
        });
        variant.VariantOfMovement!.Id.Should().Be(created.Id);
        database.Db.ChangeTracker.Clear();
        (await client.GetMovementAsync(created.Id)).Variants.Should().ContainSingle().Which.Id.Should().Be(variant.Id);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.DeleteMovementAsync(created.Id))).StatusCode.Should().Be(409);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.DeleteMovementAsync(forbidden.Id.Value))).StatusCode.Should().Be(403);

        await client.DeleteMovementAsync(variant.Id);
        database.Db.ChangeTracker.Clear();
        var deleted = (await database.Db.Movements.FindAsync(MovementId.FromGuid(variant.Id)))!;
        deleted.Audit.IsDeleted.Should().BeTrue();
        deleted.Audit.DeletedBy.Should().Be(owner.Id);
        (await client.GetAllMovementsAsync()).Should().NotContain(item => item.Id == variant.Id);
    }
}
