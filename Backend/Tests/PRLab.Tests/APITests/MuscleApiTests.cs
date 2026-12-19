using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Features.Muscle;
using PRLab.Application.Results;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tests.ApplicationTests.Equipment;
using Client = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class MuscleApiTests
{
    [Fact]
    public async Task Deletion_WhenCallerIsUnauthorizedOrMovementReferencesMuscle_ShouldPreserveMuscle()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var admin = User.New("Administrator", UserRole.Admin);
        var regularUser = User.New("Regular user", UserRole.User);
        var muscle = Muscle.New("Referenced muscle", null, BodySection.UpperBody, Description.None(), admin);
        var movement = Movement.NewBuiltIn("Movement", MovementCategory.NewBuiltIn("Strength", "Description", BaseMovementCategory.Resistance),
            Description.None(), WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        movement.AddMuscle(muscle.Id, MuscleRole.Primary);
        database.Db.AddRange(admin, regularUser, muscle, movement);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var repository = new MuscleRepository(database.Db);
        var request = new DeleteMuscleCommand(muscle.Id);
        var unauthenticated = new MuscleRequestHandler(repository, new CurrentUserProbe(null));
        (await unauthenticated.Handle(request, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Unauthorized);
        var unauthorized = new MuscleRequestHandler(repository, new CurrentUserProbe(regularUser));
        (await unauthorized.Handle(request, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Forbidden);
        var authorized = new MuscleRequestHandler(repository, new CurrentUserProbe(admin));
        (await authorized.Handle(request, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Conflict);
        (await repository.GetByIdAsync(muscle.Id, default))!.Audit.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task ManagementCrud_ThroughGeneratedClient_ShouldPreserveFunctionsAndAntagonistOperations()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var admin = User.New("Muscle administrator", UserRole.Admin);
        var antagonist = Muscle.New("Triceps", "Triceps brachii", BodySection.UpperBody, Description.None(), admin);
        var secondAntagonist = Muscle.New("Deltoid", null, BodySection.UpperBody, Description.None(), admin);
        database.Db.AddRange(admin, antagonist, secondAntagonist);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(MuscleController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSwagger();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        builder.Services.AddSingleton(Options.Create(new DevAuthenticationOptions { UserId = admin.Id.Value }));
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementMusclesClient(http);
        var created = await client.CreateMuscleAsync(new Client.MusclePostDTO
        {
            Name = "Biceps",
            LatinName = "Biceps brachii",
            BodySection = Client.BodySection.UpperBody,
            Descriptor = new() { Content = "Elbow flexor" },
            Functions = [new() { Function = Client.MuscleFunction.ElbowFlexion, Role = Client.MuscleFunctionRole.Primary }],
            AntagonistIds = [antagonist.Id.Value, secondAntagonist.Id.Value]
        });

        created.Functions.Should().ContainSingle().Which.Role.Should().Be(Client.MuscleFunctionRole.Primary);
        created.Antagonists.Select(item => item.Id).Should().BeEquivalentTo([antagonist.Id.Value, secondAntagonist.Id.Value]);
        (await client.GetMuscleAsync(created.Id)).LatinName.Should().Be("Biceps brachii");
        (await client.GetMusclesByFunctionsAsync([Client.MuscleFunction.ElbowFlexion], [Client.MuscleFunctionRole.Primary], Client.MuscleFunctionMatchMode.All))
            .Should().ContainSingle().Which.Id.Should().Be(created.Id);

        database.Db.ChangeTracker.Clear();
        var updated = await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO
        {
            Name = "Updated biceps",
            Functions =
            [
                new() { Function = Client.MuscleFunction.ElbowFlexion, Role = Client.MuscleFunctionRole.Secondary },
                new() { Function = Client.MuscleFunction.ShoulderFlexion, Role = Client.MuscleFunctionRole.Primary }
            ]
        });
        updated.Functions.Should().HaveCount(2);
        updated.Antagonists.Should().HaveCount(2);
        updated.Description.Content.Should().Be("Elbow flexor");
        updated.Functions.Single(item => item.Function == Client.MuscleFunction.ElbowFlexion)
            .Role.Should().Be(Client.MuscleFunctionRole.Secondary);

        var invalid = await Assert.ThrowsAsync<Client.ApiException<Client.ValidationProblemDetails>>(() =>
            client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO
            {
                Name = "Invalid update",
                Functions =
                [
                    new() { Function = Client.MuscleFunction.ElbowFlexion, Role = Client.MuscleFunctionRole.Primary },
                    new() { Function = Client.MuscleFunction.ElbowFlexion, Role = Client.MuscleFunctionRole.Secondary }
                ]
            }));
        invalid.Result.Errors.Should().ContainKey("functions");
        database.Db.ChangeTracker.Clear();
        (await client.GetMuscleAsync(created.Id)).Name.Should().Be("Updated biceps");

        (await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { Name = "Biceps" })).Functions.Should().HaveCount(2);

        var replacedAntagonists = await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO
        {
            Name = "Biceps",
            AntagonistIds = [secondAntagonist.Id.Value]
        });
        replacedAntagonists.Antagonists.Should().ContainSingle().Which.Id.Should().Be(secondAntagonist.Id.Value);

        var invalidAntagonist = await Assert.ThrowsAsync<Client.ApiException<Client.ValidationProblemDetails>>(() =>
            client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { Name = "Invalid antagonist", AntagonistIds = [created.Id] }));
        invalidAntagonist.Result.Errors.Should().ContainKey("antagonistIds");
        var invalidMissing = await Assert.ThrowsAsync<Client.ApiException<Client.ValidationProblemDetails>>(() =>
            client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { AntagonistIds = [Guid.NewGuid()] }));
        invalidMissing.Result.Errors.Should().ContainKey("antagonistIds");
        database.Db.ChangeTracker.Clear();
        (await client.GetMuscleAsync(created.Id)).Name.Should().Be("Biceps");
        (await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { AntagonistIds = null }))
            .Antagonists.Should().ContainSingle().Which.Id.Should().Be(secondAntagonist.Id.Value);

        (await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { AntagonistIds = [] })).Antagonists.Should().BeEmpty();
        database.Db.ChangeTracker.Clear();
        (await client.GetMuscleAsync(created.Id)).Antagonists.Should().BeEmpty();
        (await database.Db.Set<MuscleAntagonist>().AnyAsync(link => link.MuscleId == MuscleId.FromGuid(created.Id)))
            .Should().BeFalse();

        (await client.AddAntagonistAsync(created.Id, antagonist.Id.Value)).Antagonists.Should().ContainSingle().Which.Id.Should().Be(antagonist.Id.Value);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.DeleteMuscleAsync(antagonist.Id.Value)))
            .StatusCode.Should().Be(409);
        (await client.RemoveAntagonistAsync(created.Id, antagonist.Id.Value)).Antagonists.Should().BeEmpty();
        (await client.UpdateAntagonistsAsync(created.Id, new Client.MuscleAntagonistsPutDTO { AntagonistIds = [antagonist.Id.Value] }))
            .Antagonists.Should().ContainSingle();
        (await client.UpdateAntagonistsAsync(created.Id, new Client.MuscleAntagonistsPutDTO { AntagonistIds = [] }))
            .Antagonists.Should().BeEmpty();
        (await client.UpdateMuscleAsync(created.Id, new Client.MusclePutDTO { Functions = [] })).Functions.Should().BeEmpty();
        await client.DeleteMuscleAsync(created.Id);
        database.Db.ChangeTracker.Clear();
        var persisted = (await database.Db.Muscles.FindAsync(MuscleId.FromGuid(created.Id)))!;
        persisted.Audit.IsDeleted.Should().BeTrue();
        persisted.Audit.DeletedBy.Should().Be(admin.Id);
        (await client.GetAllMusclesAsync()).Should().NotContain(muscle => muscle.Id == created.Id);
        (await Assert.ThrowsAsync<Client.ApiException<Client.ProblemDetails>>(() => client.GetMuscleAsync(created.Id))).StatusCode.Should().Be(404);
    }
}
