using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Consumer;
using PRLab.API.Modularity;
using PRLab.ApiClient;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Repositories;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.UserServices;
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
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => consumer.ListEquipmentAsync(new CancellationToken(canceled: true)));

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>();
        AssertGeneratedOperations(swagger, "management", typeof(Management.IManagementEquipmentClient), managementServices);
        AssertGeneratedOperations(swagger, "consumer", typeof(Consumer.IConsumerEquipmentClient), consumerServices);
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
        Assert.Equal(categoryId, omittedMovement.MovementCategoryId);

        movement.ClearTechnique();
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => movementClient.UpdateMovementAsync(movementId, movement));
        var clearedMovement = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Movement.MovementPutDTO>(
            handler.Body, ApiTestJson.Options)!;
        Assert.True(clearedMovement.WasTechniqueProvided);
        Assert.Null(clearedMovement.Technique);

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

        step.ClearExecutionDetails();
        step.EquipmentConfigurations = [];
        await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => exerciseClient.UpdateExerciseAsync(exerciseId, exercise));
        var clearedExercise = JsonSerializer.Deserialize<PRLab.API.DTO.Management.Exercise.ExercisePutDTO>(
            handler.Body, ApiTestJson.Options)!;
        var clearedStep = Assert.Single(clearedExercise.Blocks!);
        Assert.True(clearedStep.WasExecutionDetailsProvided);
        Assert.Null(clearedStep.ExecutionDetails);
        Assert.Empty(clearedStep.EquipmentConfigurations!);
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
