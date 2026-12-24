using PRLab.ImportExport.Modularity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.WorkoutFormatting;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Infrastructure.Modularity;
using PRLab.Tools.Commands;
using PRLab.Tools.Commands.WorkoutImport;

namespace PRLab.Tools.Modularity;

public static class PRToolServicesExtensions
{
    public static IServiceCollection AddPRToolHandlers(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddScoped<ToolCommandHandler>()
            .AddScoped<ToolCommandUsageLogger>()
            .AddSeedHandling()
            .AddToolImportHandling(configuration)
            .AddScoped<ShowWorkoutCommandHandler>();
    }

    public static IServiceCollection AddSeedHandling(this IServiceCollection services)
    {
        return services
            .AddScoped<SeedToolCommandHandler>()
            .AddScoped<ExportSeedToolCommandHandler>();
    }
    
    public static IServiceCollection AddToolImportHandling(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddWorkoutFormatting()
            .AddScoped<ImportWorkoutCommandHandler>();
    }
    
    
    public static IServiceCollection AddPRLabToolServices(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment,
        IClock clock,
        IAppLogger logger )
    {
       return services
           .AddUtilities(clock, logger)
           .AddInfrastructure(configuration, isDevelopment ,logger)
           .AddDataSeeding(configuration, logger)
           .AddPRToolHandlers(configuration);
    }
}
