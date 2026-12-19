using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Seeding.Config;
using PRLab.Infrastructure.UserServices;

namespace PRLab.API.Modularity;

public static class AppExtension
{
    public static async Task Initialize(this WebApplication app, IAppLogger logger)
    {
        //do common initialization here
        
        if (app.Environment.IsDevelopment())
        {
           await app.InitializeForDevelopment(logger);
        }
    }
    
    public static async Task InitializeForDevelopment(this WebApplication app, IAppLogger logger)
    {
        logger.Log(nameof(InitializeForDevelopment), "Initializing...");
        
        await using var scope = app.Services.CreateAsyncScope();

        var userInitializer = scope.ServiceProvider
            .GetRequiredService<DevelopmentUserInitializer>();

        await userInitializer.EnsureCreatedAsync();
        logger.Log(nameof(InitializeForDevelopment),  $"Initialized {nameof(DevelopmentUserInitializer)}");
    }
    
    public static void ConfigureRequestPipeline(this WebApplication app)
    {
        app.UseExceptionHandler(error => error.Run(context =>
            Results.Problem(statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context)));
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.ConfigureSwagger();
        }

        app.UseHttpsRedirection();
        // app.UseAuthentication();
        app.UseAuthorization();
        // app.UseCors();
    }
    
    public static void MapEndpoints(this WebApplication app)
    {
        app.MapControllers();
        app.MapGet("/healthz", () => TypedResults.Ok(new HealthResponse(true))).WithName("Health");
    }

    public static async Task RunApplicationAsync(
        this WebApplication app,
        IAppLogger logger,
        Clock clock)
    {
        using var scope = app.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<PRLabPgDBContext>();

        db.AddLogger(logger);
        db.AddClock(clock);

        logger.Log("Migrating DB");
        await db.Database.MigrateAsync();
        logger.Log("Migrating DB - Completed");

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        logger.Log("Pending migrations: " + (pending.Length == 0 ? "none" : string.Join(", ", pending)));

        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
        logger.Log("Applied migrations: " + (applied.Length == 0 ? "none" : string.Join(", ", applied)));

        logger.Log("Can connect: " + await db.Database.CanConnectAsync());
        logger.Log("Database provider: " + db.Database.ProviderName);
        logger.Log("Connection string hash (for sanity): " + db.Database.GetDbConnection().ConnectionString.GetHashCode());

        // no need to seed now
        // await app.SeedInitialData(scope, logger);

        await app.RunAsync();
    }

    private static async Task SeedInitialData(
        this WebApplication app,
        IServiceScope scope,
        IAppLogger logger)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var option = scope.ServiceProvider.GetRequiredService<SeedingOptions>();
        
        logger.Log("Seeding development data");

        await seeder.SeedAsync(option.EntitiesToSeed);
        logger.Log("Seeding development data - Completed");
    }

    private sealed record HealthResponse(bool Ok);
}
