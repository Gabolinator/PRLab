using MudBlazor.Services;
using PRLab.ApiClient;
using PRLab.Common.Logging;
using PRLab.Management.Web.Config;

namespace PRLab.Management.Web.Modularity;

public static class BuilderExtensions
{
    public static void ConfigureServices(this WebApplicationBuilder builder, IAppLogger logger)
    {
        IServiceCollection services = builder.Services;
        IConfiguration configuration = builder.Configuration;

        services.AddSingleton(logger);
        services.AddRazorComponents()
            .AddInteractiveServerComponents();
        services.AddMudServices();
        services.Configure<SectionExpansionOptions>(configuration.GetSection("SectionExpansion"));
        services.AddManagementStore();
        services.AddManagementApi(configuration);
    }

    private static void AddManagementApi(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetRequiredSection("ManagementApi").Get<ManagementApiOptions>();
        var baseAddress = options?.BaseAddress
            ?? throw new InvalidOperationException("Configure ManagementApi:BaseAddress.");

        services.AddPRLabManagementClients(baseAddress);
    }
}
