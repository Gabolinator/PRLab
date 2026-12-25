using MudBlazor.Services;
using PRLab.ApiClient;
using PRLab.Common.Logging;
using PRLab.Management.Web.Config;
using PRLab.Management.Web.Modularity;

public static class ManagementServiceCollectionExtensions
{
    public static IServiceCollection AddManagementServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IAppLogger logger)
    {
        services.AddSingleton(logger);

        services
            .AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddMudServices();

        services.Configure<SectionExpansionOptions>(
            configuration.GetSection("SectionExpansion"));

        services.AddManagementStore();
        services.AddManagementImport();
        services.AddManagementApi(configuration);

        return services;
    }

    private static IServiceCollection AddManagementApi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration
            .GetRequiredSection("ManagementApi")
            .Get<ManagementApiOptions>();

        var baseAddress = options?.BaseAddress
                          ?? throw new InvalidOperationException(
                              "Configure ManagementApi:BaseAddress.");

        services.AddPRLabManagementClients(baseAddress);

        return services;
    }
}