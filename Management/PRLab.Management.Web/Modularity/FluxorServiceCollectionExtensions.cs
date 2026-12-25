using Fluxor;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Models.Import.Adapters;

namespace PRLab.Management.Web.Modularity;

public static class FluxorServiceCollectionExtensions
{
    public static IServiceCollection AddManagementStore(this IServiceCollection services) =>
        services.AddScoped<ISeedImportAdapter, EquipmentImportAdapter>()
            .AddScoped<ISeedImportAdapter, MovementCategoryImportAdapter>()
            .AddFluxor(options => options
            .WithLifetime(StoreLifetime.Scoped)
            .ScanAssemblies(typeof(FluxorServiceCollectionExtensions).Assembly));
}
