using System.Net;
using System.Text;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Visibility;
using PRLab.API.Modularity;
using PRLab.Application.Features.Visibility;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;
using PRLab.Tests.InfrastructureTests;
using Swashbuckle.AspNetCore.Swagger;
using Client = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class VisibilityApiTests
{
    [Fact]
    public async Task Controller_WhenInvoked_ShouldDispatchTypedCommandAndPropagateResultAndCancellation()
    {
        var probe = new CommandProbe();
        using var services = new ServiceCollection()
            .AddPRLabApplication()
            .AddSingleton<IRequestHandler<ChangeEntityVisibilityCommand, Result<bool>>>(probe)
            .BuildServiceProvider();
        var controller = new VisibilityController(services.GetRequiredService<ISender>());
        using var cancellation = new CancellationTokenSource();
        var id = Guid.NewGuid();
        var response = await controller.SetVisibility(EntityType.Workout, id,
            new VisibilityPutDTO { VisibilityScope = VisibilityScope.Shared }, cancellation.Token);
        response.Should().BeOfType<NoContentResult>();
        probe.Command.Should().Be(new ChangeEntityVisibilityCommand(EntityType.Workout, id, VisibilityScope.Shared));
        probe.Token.Should().Be(cancellation.Token);

        probe.Result = Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        response = await controller.SetVisibility(EntityType.Exercise, id,
            new VisibilityPutDTO { VisibilityScope = VisibilityScope.Private }, cancellation.Token);
        response.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Visibility_WhenRequestedViaGeneratedClient_PersistsForAllSupportedEntities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Visibility owner", UserRole.User);
        var other = User.New("Other owner", UserRole.User);
        var equipment = Equipment.NewUserCreated("Barbell", "Description", owner);
        equipment.AddAlias("BB");
        var category = MovementCategory.NewUserCreated("Category", "Description", BaseMovementCategory.Hybrid, owner);
        var movement = Movement.NewUserCreated("Movement", category.Id, "Description", owner,
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.NewUserCreated("Exercise", "Description", owner);
        var workout = Workout.NewUserCreated("Workout", "Description", owner);
        var builtIn = Equipment.NewBuiltIn("Built-in equipment", "Description");
        var hidden = Equipment.NewUserCreated("Hidden equipment", "Description", other);
        database.Db.AddRange(owner, other, equipment, category, movement, exercise, workout, builtIn, hidden);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(VisibilityController).Assembly.GetName().Name,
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
        var client = new Client.ManagementVisibilityClient(http);
        var payload = new Client.VisibilityPutDTO { VisibilityScope = Client.VisibilityScope.Public };
        foreach (var (type, id) in new[]
        {
            (Client.EntityType.Equipment, equipment.Id.Value),
            (Client.EntityType.MovementCategory, category.Id.Value),
            (Client.EntityType.Movement, movement.Id.Value),
            (Client.EntityType.Exercise, exercise.Id.Value),
            (Client.EntityType.Workout, workout.Id.Value)
        })
        {
            await client.SetVisibilityAsync(type, id, payload);
        }

        database.Db.ChangeTracker.Clear();
        var persistedEquipment = (await database.Db.Equipments.FindAsync(equipment.Id))!;
        persistedEquipment.Visibility.Scope.Should().Be(VisibilityScope.Public);
        persistedEquipment.Ownership.Should().Be(equipment.Ownership);
        persistedEquipment.Audit.UpdatedBy.Should().Be(owner.Id);
        persistedEquipment.Audit.CreatedBy.Should().Be(owner.Id);
        var audit = persistedEquipment.Audit;
        (await database.Db.MovementCategories.FindAsync(category.Id))!.Visibility.Scope.Should().Be(VisibilityScope.Public);
        (await database.Db.Movements.FindAsync(movement.Id))!.Visibility.Scope.Should().Be(VisibilityScope.Public);
        (await database.Db.Exercises.FindAsync(exercise.Id))!.Visibility.Scope.Should().Be(VisibilityScope.Public);
        (await database.Db.Workouts.FindAsync(workout.Id))!.Visibility.Scope.Should().Be(VisibilityScope.Public);
        database.Db.ChangeTracker.Clear();

        await client.SetVisibilityAsync(Client.EntityType.Equipment, equipment.Id.Value, payload);
        database.Db.ChangeTracker.Clear();
        (await database.Db.Equipments.FindAsync(equipment.Id))!.Audit.Should().Be(audit);
        var detail = await new Client.ManagementEquipmentClient(http).GetEquipmentAsync(equipment.Id.Value);
        detail.Visibility.Should().Be(Client.VisibilityScope.Public);
        detail.Name.Should().Be("Barbell");
        detail.Descriptor.Content.Should().Be("Description");
        detail.Aliases.Should().ContainSingle().Which.Should().Be("BB");

        var path = $"api/management/visibility/equipment/{equipment.Id.Value}";
        foreach (var body in new[] { "{}", """{"visibilityScope":"Unknown"}""", """{"visibilityScope":2}""" })
        {
            using var response = await http.PutAsync(path, new StringContent(body, Encoding.UTF8, "application/json"));
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        }

        foreach (var (route, status) in new[]
        {
            ($"api/management/visibility/user/{equipment.Id.Value}", HttpStatusCode.BadRequest),
            ("api/management/visibility/equipment/invalid", HttpStatusCode.BadRequest),
            ($"api/management/visibility/equipment/{Guid.Empty}", HttpStatusCode.BadRequest),
            ($"api/management/visibility/equipment/{Guid.NewGuid()}", HttpStatusCode.NotFound),
            ($"api/management/visibility/equipment/{builtIn.Id.Value}", HttpStatusCode.Forbidden),
            ($"api/management/visibility/equipment/{hidden.Id.Value}", HttpStatusCode.NotFound)
        })
        {
            using var response = await http.PutAsync(route,
                new StringContent("""{"visibilityScope":"Private"}""", Encoding.UTF8, "application/json"));
            response.StatusCode.Should().Be(status);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        }

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>();
        const string operationPath = "/api/management/visibility/{entityType}/{id}";
        var management = swagger.GetSwagger("management");
        management.Paths.Should().ContainKey(operationPath);
        management.Paths[operationPath].Operations!.Values.Should().ContainSingle()
            .Which.OperationId.Should().Be("ManagementVisibility_SetVisibility");
        management.Components!.Schemas!["VisibilityPutDTO"].Required.Should().Contain("visibilityScope");
        swagger.GetSwagger("consumer").Paths.Should().NotContainKey(operationPath);
    }

    private sealed class CommandProbe : IRequestHandler<ChangeEntityVisibilityCommand, Result<bool>>
    {
        public ChangeEntityVisibilityCommand? Command { get; private set; }
        public CancellationToken Token { get; private set; }
        public Result<bool> Result { get; set; } = Result<bool>.SuccessResult(false);

        public Task<Result<bool>> Handle(ChangeEntityVisibilityCommand request, CancellationToken cancellationToken)
        {
            Command = request;
            Token = cancellationToken;
            return Task.FromResult(Result);
        }
    }
}
