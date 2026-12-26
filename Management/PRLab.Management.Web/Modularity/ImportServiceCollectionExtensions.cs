using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Models.Import.Adapters;

namespace PRLab.Management.Web.Modularity;

public static class ImportServiceCollectionExtensions
{
    public static IServiceCollection AddManagementImport(
        this IServiceCollection services) =>
        services
            .AddScoped<ISeedImportAdapter, EquipmentImportAdapter>()
            .AddScoped<ISeedImportAdapter, MovementCategoryImportAdapter>()
            .AddScoped<ISeedImportAdapter, MuscleImportAdapter>()
            .AddScoped<ISeedImportAdapter, MovementImportAdapter>()
            .AddScoped<ISeedImportAdapter, ExerciseImportAdapter>()
            .AddScoped<ISeedImportAdapter, WorkoutImportAdapter>();
}