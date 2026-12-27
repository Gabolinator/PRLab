using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Consumer;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.ImportExport.Modularity;

namespace PRLab.Tests.APITests;

public sealed class ApiErrorsTests
{
    [Fact]
    public async Task HttpErrorsUseProblemDetailsAndKeepServerDetailsPrivate()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentController).Assembly.GetName().Name,
            EnvironmentName = "Development"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSelectedEntityExports().AddInteractiveEntitiesImport();
        builder.Services.AddWorkoutImport(builder.Configuration);
        builder.Services.AddSingleton<PRLab.Common.Utilities.IClock, PRLab.Common.Utilities.Clock>();
        builder.Services.AddSingleton<ISystemUserProvider, DevSystemUserProvider>();
        builder.Services.AddSingleton<PRLab.Common.Logging.IAppLogger, PRLab.Common.Logging.PRLabLogger>();
        builder.Services.AddSwagger();
        builder.Services.AddDbContext<PRLabPgDBContext>(options => options.UseSqlite("Data Source=:memory:"));
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var emptyId = await client.GetAsync($"/api/equipment/{Guid.Empty}");
        using var emptyProblem = await ReadProblem(emptyId, HttpStatusCode.BadRequest);
        Assert.Equal(
            "Equipment id cannot be empty.",
            emptyProblem.RootElement.GetProperty("errors").GetProperty("request")[0].GetString());

        using var emptyManagementId = await client.GetAsync($"/api/management/equipment/{Guid.Empty}");
        using var managementProblem = await ReadProblem(emptyManagementId, HttpStatusCode.BadRequest);
        Assert.Equal("Equipment id cannot be empty.", managementProblem.RootElement.GetProperty("errors").GetProperty("request")[0].GetString());

        using var invalidBody = new StringContent("{", Encoding.UTF8, "application/json");
        using var badJson = await client.PostAsync("/api/management/equipment", invalidBody);
        using var validationProblem = await ReadProblem(badJson, HttpStatusCode.BadRequest);
        Assert.NotEmpty(validationProblem.RootElement.GetProperty("errors").EnumerateObject());

        using var missing = await client.GetAsync("/api/missing");
        using var missingProblem = await ReadProblem(missing, HttpStatusCode.NotFound);

        // The fixture database has no tables, so the repository query fails inside the action.
        using var failure = await client.GetAsync("/api/equipment");
        using var serverProblem = await ReadProblem(failure, HttpStatusCode.InternalServerError);
        Assert.False(serverProblem.RootElement.TryGetProperty("detail", out _));
        Assert.DoesNotContain("SQLite", serverProblem.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);

        using var managementFailure = await client.GetAsync("/api/management/equipment");
        using var managementServerProblem = await ReadProblem(managementFailure, HttpStatusCode.InternalServerError);
        Assert.False(managementServerProblem.RootElement.TryGetProperty("detail", out _));
        Assert.DoesNotContain("SQLite", managementServerProblem.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);

        using var swagger = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        Assert.True(swagger.RootElement.GetProperty("paths").TryGetProperty("/healthz", out _));
    }

    private static async Task<JsonDocument> ReadProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)status, problem.RootElement.GetProperty("status").GetInt32());
        return problem;
    }
}
