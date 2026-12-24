using PRLab.ImportExport.Modularity;


using Microsoft.EntityFrameworkCore;
using PRLab.API.DTO.Shared.Serialization;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.Modularity;
using PRLab.Application.Modularity;


namespace PRLab.API.Modularity;

public static class BuilderExtensions
{
    public static void ConfigureEnvironment(this WebApplicationBuilder builder, IAppLogger logger)
    {
        // TODO: remove or make configurable before shipping to production.
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Configuration.AddUserSecrets<Program>(optional: true);
       
        logger.Log($"ENV: {builder.Environment.EnvironmentName}");
     
    }
    
    
   public static void ConfigureServices(this WebApplicationBuilder builder, IAppLogger logger, IClock clock)
   {
       IServiceCollection services = builder.Services;
       IConfiguration configuration =  builder.Configuration;

       services.AddUtilities(clock, logger)
           .AddInfrastructure(configuration, builder.Environment.IsDevelopment() ,logger)
           .AddDataSeeding(configuration, logger)
           .AddEquipmentSeedExport()
           .AddPRLabApplication()
           .AddSwagger()
           .AddPRLabControllers();
   }
}
