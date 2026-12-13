using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Consumer;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Shared.Equipment;
using PRLab.API.Modularity;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;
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
        var management = new EquipmentManagementController(repository, null!, new PRLabLogger());
        var list = await consumer.ListEquipment();
        var summaries = Assert.IsAssignableFrom<IReadOnlyList<EquipmentSummaryDTO>>(
            Assert.IsType<OkObjectResult>(list.Result).Value);
        var summary = Assert.Single(summaries);
        Assert.Equal(publicEquipment.Id, summary.Id);
        Assert.Equal(publicEquipment.Name, summary.Name);

        var detail = await consumer.GetEquipment(publicEquipment.Id.Value);
        var payload = Assert.IsType<EquipmentSummaryDTO>(Assert.IsType<OkObjectResult>(detail.Result).Value);
        Assert.Equal(summary, payload);
        var json = JsonSerializer.SerializeToElement(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(["id", "name"], json.EnumerateObject().Select(property => property.Name).Order());

        foreach (var id in new[] { privateEquipment.Id.Value, sharedEquipment.Id.Value, deletedEquipment.Id.Value, Guid.NewGuid() })
        {
            Assert.IsType<NotFoundResult>((await consumer.GetEquipment(id)).Result);
        }

        var badRequest = Assert.IsType<ObjectResult>((await consumer.GetEquipment(Guid.Empty)).Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);

        var managementResponse = Assert.IsType<OkObjectResult>(await management.GetEquipment(publicEquipment.Id.Value));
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
        builder.Services.AddControllers();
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
        Assert.Equal(58, routes.Count(route => route.Contains(" /api/management/", StringComparison.Ordinal)));
        Assert.Contains("GET /api/management/users/me", routes);
        Assert.Contains("GET /api/management/users/{id:guid}", routes);
        Assert.Contains("POST /api/management/equipment", routes);
        Assert.Contains("PUT /api/management/equipment/{id:guid}", routes);
        Assert.Equal(
            ["GET /api/equipment", "GET /api/equipment/{id:guid}"],
            routes.Where(route => route.Contains(" /api/equipment", StringComparison.Ordinal)).Order());

        var descriptions = app.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
            .ApiDescriptionGroups.Items.SelectMany(group => group.Items).ToArray();
        AssertResponseType(descriptions, "GET", "api/equipment", StatusCodes.Status200OK, typeof(IReadOnlyList<EquipmentSummaryDTO>));
        AssertResponseType(descriptions, "GET", "api/equipment/{id}", StatusCodes.Status200OK, typeof(EquipmentSummaryDTO));
        AssertResponseType(descriptions, "GET", "api/equipment/{id}", StatusCodes.Status404NotFound, typeof(ProblemDetails));
        AssertResponseType(descriptions, "GET", "api/management/equipment/{id}", StatusCodes.Status200OK, typeof(EquipmentGetDTO));
        AssertResponseType(descriptions, "POST", "api/management/equipment", StatusCodes.Status201Created, typeof(EquipmentGetDTO));

        var openApi = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        Assert.Contains("/api/equipment/{id}", openApi.Paths.Keys);
        Assert.Contains("/api/management/equipment/{id}", openApi.Paths.Keys);
    }

    private static void AssertResponseType(
        IReadOnlyCollection<ApiDescription> descriptions,
        string method,
        string path,
        int status,
        Type type)
    {
        var action = Assert.Single(descriptions, description => description.HttpMethod == method && description.RelativePath == path);
        Assert.Equal(type, Assert.Single(action.SupportedResponseTypes, response => response.StatusCode == status).Type);
    }
}
