using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PRLab.API.Controllers.Consumer;
using PRLab.API.Modularity;
using PRLab.ApiClient;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Repositories;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Tests.InfrastructureTests;
using Swashbuckle.AspNetCore.Swagger;
using Consumer = PRLab.ApiClient.Consumer;
using Management = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class GeneratedApiClientTests
{
    [Fact]
    public async Task GeneratedClientsUseTheLiveControllerContracts()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Catalog fixture owner", UserRole.User);
        var publicEquipment = Equipment.NewBuiltIn("Barbell", "A straight bar");
        var privateEquipment = Equipment.NewUserCreated("Private bar", Description.None(), owner);
        database.Db.AddRange(owner, publicEquipment, privateEquipment);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSwagger();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        var apiAddress = new Uri(app.Urls.Single());
        using var consumerServices = new ServiceCollection().AddPRLabConsumerClients(apiAddress).BuildServiceProvider();
        using var managementServices = new ServiceCollection().AddPRLabManagementClients(apiAddress).BuildServiceProvider();
        Assert.Null(consumerServices.GetService<Management.IManagementEquipmentClient>());
        Assert.Null(managementServices.GetService<Consumer.IConsumerEquipmentClient>());

        var consumer = consumerServices.GetRequiredService<Consumer.IConsumerEquipmentClient>();
        var management = managementServices.GetRequiredService<Management.IManagementEquipmentClient>();
        Assert.Equal(publicEquipment.Id.Value, Assert.Single(await consumer.ListEquipmentAsync()).Id);
        var detail = await management.GetEquipmentAsync(publicEquipment.Id.Value);
        Assert.Equal(publicEquipment.Id.Value, detail.Id);
        Assert.Equal("A straight bar", detail.Descriptor.Content);
        Assert.Equal(Management.VisibilityScope.Public, detail.Visibility);

        var missingManagement = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => management.GetEquipmentAsync(Guid.NewGuid()));
        missingManagement.StatusCode.Should().Be(404);
        var missingUpdate = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => management.PutEquipmentAsync(Guid.NewGuid(), new Management.EquipmentPutDTO { Aliases = ["Missing"] }));
        missingUpdate.StatusCode.Should().Be(404);

        var missing = await Assert.ThrowsAsync<Consumer.ApiException<Consumer.ProblemDetails>>(
            () => consumer.GetEquipmentAsync(privateEquipment.Id.Value));
        Assert.Equal(404, missing.Result.Status);

        var invalid = await Assert.ThrowsAsync<Consumer.ApiException<Consumer.ValidationProblemDetails>>(
            () => consumer.GetEquipmentAsync(Guid.Empty));
        Assert.Equal(400, invalid.StatusCode);
        Assert.Contains("Equipment id cannot be empty.", invalid.Result.Errors["request"]);

        var conflict = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => management.PostEquipmentAsync(new Management.EquipmentPostDTO { Name = publicEquipment.Name }));
        Assert.Equal(409, conflict.Result.Status);
        Assert.Contains("already exists", conflict.Result.Detail);
        var unauthorized = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => management.PostEquipmentAsync(new Management.EquipmentPostDTO { Name = "Unowned", Aliases = ["UO"] }));
        unauthorized.StatusCode.Should().Be(401);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => consumer.ListEquipmentAsync(new CancellationToken(canceled: true)));

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>();
        AssertGeneratedOperations(swagger, "management", typeof(Management.IManagementEquipmentClient), managementServices);
        AssertGeneratedOperations(swagger, "management", typeof(Management.IManagementVisibilityClient), managementServices);
        AssertGeneratedOperations(swagger, "consumer", typeof(Consumer.IConsumerEquipmentClient), consumerServices);
    }

    [Fact]
    public async Task EquipmentAliases_RoundTripUsingGeneratedClientAndPersistReplacement()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Equipment owner", UserRole.User);
        database.Db.Add(owner);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSwagger();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        builder.Services.AddSingleton(Options.Create(new DevAuthenticationOptions { UserId = owner.Id.Value }));
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Management.ManagementEquipmentClient(http);
        var created = await client.PostEquipmentAsync(new Management.EquipmentPostDTO
        {
            Name = "Kettlebell",
            Descriptor = new Management.DescriptionPostDTO { Content = "Cast iron weight" },
            Aliases = [" KB ", "Kettle bell"]
        });
        created.Aliases.Should().BeEquivalentTo(["KB", "Kettle bell"]);
        database.Db.ChangeTracker.Clear();
        (await client.GetEquipmentAsync(created.Id)).Aliases.Should().BeEquivalentTo(created.Aliases);

        var omitted = await client.PutEquipmentAsync(created.Id, new Management.EquipmentPutDTO { Name = "Kettlebell" });
        omitted.Aliases.Should().BeEquivalentTo(created.Aliases);
        using var explicitNull = await http.PutAsync($"api/management/equipment/{created.Id}",
            new StringContent("""{"aliases":null}""", Encoding.UTF8, "application/json"));
        explicitNull.IsSuccessStatusCode.Should().BeTrue();
        (await client.GetEquipmentAsync(created.Id)).Aliases.Should().BeEquivalentTo(created.Aliases);

        database.Db.ChangeTracker.Clear();
        var repository = new EquipmentRepository(database.Db);
        var id = EquipmentId.FromGuid(created.Id);
        var before = (await repository.GetByIdAsync(id, default))!;
        var unchanged = await client.PutEquipmentAsync(created.Id, new Management.EquipmentPutDTO
        {
            Name = "Kettlebell", Description = new Management.DescriptionPutDTO { Content = "Cast iron weight" }, Aliases = ["k-b", "Kettle bell"]
        });
        unchanged.Aliases.Should().BeEquivalentTo(created.Aliases);
        database.Db.ChangeTracker.Clear();
        (await repository.GetByIdAsync(id, default))!.Audit.Should().Be(before.Audit);

        var replaced = await client.PutEquipmentAsync(created.Id, new Management.EquipmentPutDTO { Aliases = ["KB", "Cast iron kettlebell"] });
        replaced.Aliases.Should().BeEquivalentTo(["KB", "Cast iron kettlebell"]);
        replaced.Name.Should().Be("Kettlebell");
        replaced.Descriptor.Content.Should().Be("Cast iron weight");
        database.Db.ChangeTracker.Clear();
        var persisted = (await repository.GetByIdAsync(id, default))!;
        persisted.Aliases.Select(alias => alias.Alias.Value).Should().BeEquivalentTo(replaced.Aliases);
        persisted.Ownership.IsOwnedBy(owner).Should().BeTrue();
        persisted.Visibility.Scope.Should().Be(VisibilityScope.Private);
        persisted.Audit.UpdatedBy.Should().Be(owner.Id);
        persisted.Audit.UpdatedAt.Should().NotBeNull();

        var duplicate = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => client.PutEquipmentAsync(created.Id, new Management.EquipmentPutDTO { Name = "Changed", Aliases = ["KB", "k-b"] }));
        duplicate.Result.Errors.Keys.Should().Contain("aliases");
        database.Db.ChangeTracker.Clear();
        var afterFailure = await client.GetEquipmentAsync(created.Id);
        afterFailure.Name.Should().Be("Kettlebell");
        afterFailure.Aliases.Should().BeEquivalentTo(replaced.Aliases);
        var invalidCreate = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => client.PostEquipmentAsync(new Management.EquipmentPostDTO { Name = "Invalid alias", Aliases = ["---"] }));
        invalidCreate.Result.Errors.Keys.Should().Contain("aliases");

        var cleared = await client.PutEquipmentAsync(created.Id, new Management.EquipmentPutDTO { Aliases = [] });
        cleared.Aliases.Should().BeEmpty();
        database.Db.ChangeTracker.Clear();
        (await client.GetEquipmentAsync(created.Id)).Aliases.Should().BeEmpty();
        (await repository.GetByIdAsync(id, default))!.Aliases.Should().BeEmpty();
        var empty = await client.PostEquipmentAsync(new Management.EquipmentPostDTO { Name = "Empty aliases", Aliases = [] });
        empty.Aliases.Should().BeEmpty();
        var absent = await client.PostEquipmentAsync(new Management.EquipmentPostDTO { Name = "No aliases" });
        absent.Aliases.Should().BeEmpty();

        var category = MovementCategory.NewUserCreated("Deletion category", "Description",
            PRLab.Domain.Model.Value.Enum.Movement.BaseMovementCategory.Hybrid, owner);
        var movement = Movement.NewUserCreated("Dependent movement", category.Id, "Description", owner,
            PRLab.Domain.Model.Value.Enum.Prescription.Work.WorkTargetType.Repetitions,
            PRLab.Domain.Model.Value.Enum.Movement.MovementLaterality.Bilateral);
        movement.AddOptionalEquipment(EquipmentId.FromGuid(empty.Id), "optional", owner);
        database.Db.AddRange(category, movement);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var conflictDelete = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => client.DeleteEquipmentAsync(empty.Id));
        conflictDelete.StatusCode.Should().Be(409);

        await client.DeleteEquipmentAsync(absent.Id);
        database.Db.ChangeTracker.Clear();
        (await client.GetAllEquipmentsAsync()).Should().NotContain(item => item.Id == absent.Id);
        var deleted = (await database.Db.Equipments.FindAsync(EquipmentId.FromGuid(absent.Id)))!;
        deleted.Audit.IsDeleted.Should().BeTrue();
        deleted.Audit.DeletedBy.Should().Be(owner.Id);
        var missingDelete = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
            () => client.DeleteEquipmentAsync(absent.Id));
        missingDelete.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task GeneratedUpdateRequestsDistinguishOmissionFromClearing()
    {
        using var handler = new RequestCaptureHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var movementClient = new Management.ManagementMovementsClient(http);
        var categoryId = Guid.NewGuid();
        var movement = new Management.MovementPutDTO
        {
            Name = "Squat",
            MovementCategoryId = categoryId,
            DefaultWorkTargetType = Management.WorkTargetType.Repetitions
        };
        var movementId = Guid.NewGuid();
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => movementClient.UpdateMovementAsync(movementId, movement));
        var omittedMovement = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Movement.MovementPutDTO>(
            handler.Body, ApiTestJson.Options)!;
        Assert.False(omittedMovement.WasTechniqueProvided);
        omittedMovement.WasPrimaryPatternProvided.Should().BeFalse();
        Assert.Equal(categoryId, omittedMovement.MovementCategoryId);

        movement.ClearTechnique();
        movement.ClearPrimaryPattern();
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => movementClient.UpdateMovementAsync(movementId, movement));
        var clearedMovement = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Movement.MovementPutDTO>(
            handler.Body, ApiTestJson.Options)!;
        Assert.True(clearedMovement.WasTechniqueProvided);
        Assert.Null(clearedMovement.Technique);
        clearedMovement.WasPrimaryPatternProvided.Should().BeTrue();
        clearedMovement.PrimaryPattern.Should().BeNull();

        var exerciseClient = new Management.ManagementExercisesClient(http);
        var exerciseId = Guid.NewGuid();
        var step = new Management.ExerciseStepPutDTO
        {
            MovementId = movementId,
            Sequence = 1,
            Target = new Management.WorkTargetPutDTO { TargetType = Management.WorkTargetType.Repetitions, Value = 5 }
        };
        var exercise = new Management.ExercisePutDTO { Name = "Squat", Blocks = [step] };
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => exerciseClient.UpdateExerciseAsync(exerciseId, exercise));
        var omittedExercise = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Exercise.ExercisePutDTO>(
            handler.Body, ApiTestJson.Options)!;
        Assert.False(Assert.Single(omittedExercise.Blocks!).WasExecutionDetailsProvided);
        Assert.False(Assert.Single(omittedExercise.Blocks!).WasSideExecutionProvided);

        step.ClearExecutionDetails();
        step.ClearSideExecution();
        step.EquipmentConfigurations = [];
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => exerciseClient.UpdateExerciseAsync(exerciseId, exercise));
        var clearedExercise = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Exercise.ExercisePutDTO>(
            handler.Body, ApiTestJson.Options)!;
        var clearedStep = Assert.Single(clearedExercise.Blocks!);
        Assert.True(clearedStep.WasExecutionDetailsProvided);
        Assert.Null(clearedStep.ExecutionDetails);
        Assert.True(clearedStep.WasSideExecutionProvided);
        Assert.Null(clearedStep.SideExecution);
        Assert.Empty(clearedStep.EquipmentConfigurations!);
    }

    [Fact]
    public async Task GeneratedEquipmentClient_ShouldOmitNullAndSerializeEmptyAliasArrays()
    {
        using var handler = new RequestCaptureHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var client = new Management.ManagementEquipmentClient(http);
        var id = Guid.NewGuid();
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => client.PutEquipmentAsync(id, new Management.EquipmentPutDTO()));
        using (var omitted = JsonDocument.Parse(handler.Body))
        {
            omitted.RootElement.TryGetProperty("aliases", out _).Should().BeFalse();
        }
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => client.PutEquipmentAsync(id, new Management.EquipmentPutDTO { Aliases = [] }));
        using var empty = JsonDocument.Parse(handler.Body);
        empty.RootElement.GetProperty("aliases").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GeneratedWorkoutClientRoundTripsIsoDurationsAndDates()
    {
        using var handler = new RequestCaptureHandler
        {
            ResponseStatus = HttpStatusCode.Created,
            ResponseBody = """
                {"id":"bcf5a69b-31ac-404a-a06b-1f96904b4407","name":"Intervals","blocks":[],
                 "visibility":"Private","estimatedDuration":{"expected":"PT25M"},
                 "provenance":{"sourceType":"File","sourceItemDate":"2026-12-17","importedAt":"2026-12-17T11:00:00+02:00"}}
                """
        };
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var client = new Management.ManagementWorkoutsClient(http);
        var response = await client.CreateWorkoutAsync(new Management.WorkoutPostDTO
        {
            Name = "Intervals",
            EstimatedDuration = new Management.EstimatedDuration { Expected = TimeSpan.FromMinutes(25) }
        });

        var serverRequest = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Workout.WorkoutPostDTO>(
            handler.Body, ApiTestJson.Options);
        Assert.Equal(TimeSpan.FromMinutes(25), serverRequest?.EstimatedDuration?.Expected);
        Assert.Equal(TimeSpan.FromMinutes(25), response.EstimatedDuration?.Expected);
        Assert.Equal(new DateOnly(2026, 12, 17), response.Provenance?.SourceItemDate);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero), response.Provenance?.ImportedAt);
        Assert.Equal(TimeSpan.Zero, response.Provenance?.ImportedAt.Offset);
    }

    private static void AssertGeneratedOperations(
        ISwaggerProvider swagger,
        string document,
        Type representativeClient,
        IServiceProvider services)
    {
        var contracts = representativeClient.Assembly.GetTypes()
            .Where(type => type.IsInterface && type.Namespace == representativeClient.Namespace)
            .ToDictionary(type => type.Name);
        var operations = swagger.GetSwagger(document).Paths.Values
            .SelectMany(path => path.Operations!.Values)
            .ToArray();
        Assert.Equal(operations.Length, contracts.Values.Sum(contract => contract.GetMethods().Length));

        foreach (var operation in operations)
        {
            var parts = operation.OperationId!.Split('_', 2);
            var contract = contracts[$"I{parts[0]}Client"];
            var method = Assert.Single(contract.GetMethods(), method => method.Name == $"{parts[1]}Async");
            Assert.Equal(typeof(CancellationToken), method.GetParameters()[^1].ParameterType);
        }

        foreach (var contract in contracts.Values)
        {
            Assert.NotNull(services.GetService(contract));
        }
    }

    private sealed class RequestCaptureHandler : HttpMessageHandler
    {
        public string Body { get; private set; } = string.Empty;
        public HttpStatusCode ResponseStatus { get; init; } = HttpStatusCode.BadRequest;
        public string ResponseBody { get; init; } = """{"status":400,"errors":{"request":["Validation failed."]}}""";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(ResponseStatus)
            {
                Content = new StringContent(ResponseBody, Encoding.UTF8, ResponseStatus == HttpStatusCode.BadRequest
                    ? "application/problem+json"
                    : "application/json")
            };
        }
    }
}
