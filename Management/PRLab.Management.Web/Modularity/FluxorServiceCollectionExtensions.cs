using Fluxor;
using PRLab.Management.Web.Common.Import;

namespace PRLab.Management.Web.Modularity;

public static class FluxorServiceCollectionExtensions
{
    public static IServiceCollection AddManagementStore(this IServiceCollection services) =>
        services.AddScoped<ISeedImportAdapter, EquipmentImportAdapter>().AddFluxor(options => options
            .WithLifetime(StoreLifetime.Scoped)
            .ScanAssemblies(typeof(FluxorServiceCollectionExtensions).Assembly));
}
