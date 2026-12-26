using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Models.Import.Adapters;

namespace PRLab.Management.Web.Modularity;

public static class ImportServiceCollectionExtensions
{
    public static IServiceCollection AddManagementImport(
        this IServiceCollection services) =>
        services
            .AddScoped<IEntityImportAdapter, EquipmentImportAdapter>()
            .AddScoped<IEntityImportAdapter, MovementCategoryImportAdapter>()
            .AddScoped<IEntityImportAdapter, MuscleImportAdapter>()
            .AddScoped<IEntityImportAdapter, MovementImportAdapter>()
            .AddScoped<IEntityImportAdapter, ExerciseImportAdapter>()
            .AddScoped<IEntityImportAdapter, WorkoutImportAdapter>();
}