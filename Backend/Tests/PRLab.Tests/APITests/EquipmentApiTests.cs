using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Consumer;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Shared.Equipment;
using PRLab.API.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tests.ApplicationTests.Equipment;
using Swashbuckle.AspNetCore.Swagger;

namespace PRLab.Tests.APITests;

public sealed class EquipmentApiTests
{
    [Fact]
    public async Task ConsumerReadsExposeOnlyPublicEquipmentAndSummaryFields()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Equipment owner", UserRole.User);
        var publicEquipment = Equipment.NewBuiltIn("Dumbbell", "A free weight.");
        publicEquipment.AddAlias("DB");
        var privateEquipment = Equipment.NewUserCreated("Private equipment", Description.None(), owner);
        var sharedEquipment = Equipment.NewUserCreated(
            "Shared equipment",
            Description.None(),
            owner,
            VisibilityScope.Shared);
        var deletedEquipment = Equipment.NewBuiltIn("Deleted equipment", Description.None());
        ((IAudited)deletedEquipment).MarkDeleted();
        database.Db.AddRange(owner, publicEquipment, privateEquipment, sharedEquipment, deletedEquipment);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var repository = new EquipmentRepository(database.Db);
        var consumer = new EquipmentController(repository);
        using var application = EquipmentTestServices.Create(repository);
        var management = new EquipmentManagementController(application.GetRequiredService<ISender>());
        var list = await consumer.ListEquipment();
        var summaries = Assert.IsAssignableFrom<IReadOnlyList<EquipmentSummaryDTO>>(
            Assert.IsType<OkObjectResult>(list.Result).Value);
        var summary = Assert.Single(summaries);
        Assert.Equal(publicEquipment.Id.Value, summary.Id);
        Assert.Equal(publicEquipment.Name, summary.Name);

        var detail = await consumer.GetEquipment(publicEquipment.Id.Value);
        var payload = Assert.IsType<EquipmentSummaryDTO>(Assert.IsType<OkObjectResult>(detail.Result).Value);
        Assert.Equal(summary, payload);
        var json = JsonSerializer.SerializeToElement(payload, ApiTestJson.Options);
        Assert.Equal(["id", "name"], json.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal(publicEquipment.Id.Value, json.GetProperty("id").GetGuid());

        foreach (var id in new[] { privateEquipment.Id.Value, sharedEquipment.Id.Value, deletedEquipment.Id.Value, Guid.NewGuid() })
        {
            Assert.IsType<NotFoundResult>((await consumer.GetEquipment(id)).Result);
        }

        var badRequest = Assert.IsType<BadRequestObjectResult>((await consumer.GetEquipment(Guid.Empty)).Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);

        var managementResponse = Assert.IsType<OkObjectResult>((await management.GetEquipment(publicEquipment.Id.Value)).Result);
        var full = Assert.IsType<EquipmentGetDTO>(managementResponse.Value);
        Assert.Equal("A free weight.", full.Descriptor?.Content);
        Assert.Equal(["DB"], full.Aliases);
        Assert.Equal(VisibilityScope.Public, full.Visibility);
    }

    [Fact]
    public async Task MvcAndOpenApiDiscoverSeparateEquipmentRoutes()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentController).Assembly.GetName().Name
        });
        builder.Services.AddPRLabControllers();
        builder.Services.AddSwagger();
        await using var app = builder.Build();
        app.MapEndpoints();

        var routes =
            ((IEndpointRouteBuilder)app).DataSources
                .SelectMany(source => source.Endpoints)
                .OfType<RouteEndpoint>()
                .SelectMany(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                    .Select(method => $"{method} /{endpoint.RoutePattern.RawText}"))
                .ToArray();
        Assert.Equal(routes.Length, routes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(70, routes.Count(route => route.Contains(" /api/management/", StringComparison.Ordinal)));
        Assert.Contains("DELETE /api/management/muscles/{id:guid}", routes);
        Assert.Contains("PUT /api/management/visibility/{entityType}/{id}", routes);
        Assert.Contains("GET /api/management/users/me", routes);
        Assert.Contains("GET /api/management/users/{id:guid}", routes);
        Assert.Contains("POST /api/management/equipment", routes);
        Assert.Contains("POST /api/management/equipment/export-seed", routes);
        Assert.Contains("PUT /api/management/equipment/{id:guid}", routes);
        Assert.Contains("DELETE /api/management/movement-categories/{id:guid}", routes);
        Assert.Contains("DELETE /api/management/movements/{id:guid}", routes);
        Assert.Contains("DELETE /api/management/exercises/{id:guid}", routes);
        Assert.Equal(
            ["GET /api/equipment", "GET /api/equipment/{id:guid}"],
            routes.Where(route => route.Contains(" /api/equipment", StringComparison.Ordinal)).Order());

        var descriptions = app.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
            .ApiDescriptionGroups.Items.SelectMany(group => group.Items).ToArray();
        AssertResponseType(descriptions, "GET", "api/equipment", StatusCodes.Status200OK, typeof(IReadOnlyList<EquipmentSummaryDTO>));
        AssertResponseType(descriptions, "GET", "api/equipment/{id}", StatusCodes.Status200OK, typeof(EquipmentSummaryDTO));
        AssertResponseType(descriptions, "GET", "api/equipment/{id}", StatusCodes.Status400BadRequest, typeof(ValidationProblemDetails));
        AssertResponseType(descriptions, "GET", "api/equipment/{id}", StatusCodes.Status404NotFound, typeof(ProblemDetails));
        AssertResponseType(descriptions, "GET", "api/management/equipment/{id}", StatusCodes.Status200OK, typeof(EquipmentGetDTO));
        AssertResponseType(descriptions, "POST", "api/management/equipment", StatusCodes.Status201Created, typeof(EquipmentGetDTO));
        AssertResponseType(descriptions, "PUT", "api/management/equipment/{id}", StatusCodes.Status200OK, typeof(EquipmentGetDTO));
        AssertStatusCodes(descriptions, "POST", "api/management/equipment", 201, 400, 401, 409, 500);
        AssertStatusCodes(descriptions, "PUT", "api/management/equipment/{id}", 200, 400, 404, 409, 500);
        AssertStatusCodes(descriptions, "PUT", "api/management/visibility/{entityType}/{id}", 204, 400, 401, 403, 404, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/movement-categories/{id}", 204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "POST", "api/management/muscles", 201, 400, 409, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/muscles/{id}", 204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/movements/{id}", 204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/exercises/{id}", 204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "POST", "api/management/exercises", 201, 400, 401, 409, 500);
        AssertStatusCodes(descriptions, "PUT", "api/management/exercises/{id}", 200, 400, 404, 409, 500);
        AssertStatusCodes(descriptions, "GET", "api/management/exercises/by-movement/{movementId}", 200, 400, 500);
        AssertResponseType(descriptions, "GET", "api/management/exercises/by-movement/{movementId}", StatusCodes.Status200OK, typeof(IReadOnlyCollection<ExerciseGetDTO>));
        AssertStatusCodes(descriptions, "DELETE", "api/management/movements/{id}/execution-positions/{positionId}",
            204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/workouts/{id}/blocks/{assignmentId}",
            200, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "PUT", "api/management/workouts/{id}", 200, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "DELETE", "api/management/workouts/{id}", 204, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "POST", "api/management/workouts/{id}/blocks", 200, 400, 401, 403, 404, 409, 500);
        AssertStatusCodes(descriptions, "PUT", "api/management/workouts/{id}/blocks/order", 200, 400, 401, 403, 404, 409, 500);

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>();
        var openApi = swagger.GetSwagger("v1");
        Assert.Contains("/api/equipment/{id}", openApi.Paths.Keys);
        Assert.Contains("/api/management/equipment/{id}", openApi.Paths.Keys);
        Assert.All(swagger.GetSwagger("consumer").Paths.Keys, path => Assert.StartsWith("/api/equipment", path));
        Assert.All(swagger.GetSwagger("management").Paths.Keys, path => Assert.StartsWith("/api/management/", path));
        Assert.Equal(2, swagger.GetSwagger("consumer").Paths.Count);

        var operations = openApi.Paths.Values.SelectMany(path => path.Operations!.Values).ToArray();
        Assert.Equal(routes.Count(route => route.Contains(" /api/", StringComparison.Ordinal)), operations.Length);
        Assert.All(operations, operation => Assert.False(string.IsNullOrWhiteSpace(operation.OperationId)));
        Assert.Equal(operations.Length, operations.Select(operation => operation.OperationId).Distinct().Count());
        Assert.Contains(operations, operation => operation.OperationId == "ConsumerEquipment_GetEquipment");
        Assert.Contains(operations, operation => operation.OperationId == "ManagementEquipment_GetEquipment");
        Assert.Contains(operations, operation => operation.OperationId == "ManagementExercises_DeleteExercise");

        var schemas = openApi.Components!.Schemas!;
        Assert.Contains("Omission, null, or an empty array", schemas["EquipmentPostDTO"].Properties!["aliases"].Description);
        Assert.Contains("empty array clears", schemas["EquipmentPutDTO"].Properties!["aliases"].Description);
        Assert.Equal("uuid", schemas["EquipmentSummaryDTO"].Properties!["id"].Format);
        Assert.Equal("uuid", schemas["RepExecutionOverride"].Properties!["exerciseStepId"].Format);
        Assert.Equal("duration", schemas["PaceTarget"].Properties!["duration"].Format);
        Assert.NotEmpty(schemas["VisibilityScope"].Enum!);

        Assert.All(descriptions.Where(action => action.ActionDescriptor is ControllerActionDescriptor), action =>
        {
            Assert.Contains(action.SupportedResponseTypes, response => response.StatusCode == StatusCodes.Status500InternalServerError);
            Assert.DoesNotContain(action.SupportedResponseTypes, response =>
                response.StatusCode is StatusCodes.Status200OK or StatusCodes.Status201Created && response.Type == typeof(void));
        });
    }

    private static void AssertResponseType(
        IReadOnlyCollection<ApiDescription> descriptions,
        string method,
        string path,
        int status,
        Type type)
    {
        var action = Assert.Single(descriptions, description => description.HttpMethod == method && description.RelativePath == path);
        var response = Assert.Single(action.SupportedResponseTypes, response => response.StatusCode == status);
        Assert.Equal(type, response.Type);
        if (status >= 400)
        {
            Assert.Contains(response.ApiResponseFormats, format => format.MediaType == "application/problem+json");
        }
    }

    private static void AssertStatusCodes(
        IReadOnlyCollection<ApiDescription> descriptions,
        string method,
        string path,
        params int[] statuses)
    {
        var action = Assert.Single(descriptions, description => description.HttpMethod == method && description.RelativePath == path);
        Assert.Equal(statuses, action.SupportedResponseTypes.Select(response => response.StatusCode).Order());
    }
}
