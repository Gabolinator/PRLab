using Fluxor;

namespace PRLab.Management.Web.Modularity;

public static class FluxorServiceCollectionExtensions
{
    public static IServiceCollection AddManagementStore(this IServiceCollection services) =>
        services
            .AddFluxor(options => options
            .WithLifetime(StoreLifetime.Scoped)
            .ScanAssemblies(typeof(FluxorServiceCollectionExtensions).Assembly));
}
