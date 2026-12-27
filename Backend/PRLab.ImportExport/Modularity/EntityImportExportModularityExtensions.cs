using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.MovementCategory;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.Import;

namespace PRLab.ImportExport.Modularity;

public static class EntityImportExportModularityExtensions
{
    public static IServiceCollection AddInteractiveEntitiesImport(this IServiceCollection services) =>
        services.AddEquipmentInteractiveImport()
            .AddMovementCategoryInteractiveImport()
            .AddScoped<PRLab.Infrastructure.WorkoutImport.Materialization.WorkoutReviewProjector>()
            .AddScoped<PRLab.Application.Features.Workout.IWorkoutAnalysisService, WorkoutAnalysisService>()
            .AddScoped<WorkoutInteractiveImport>().AddScoped<PRLab.Application.Features.Workout.IWorkoutImportService, WorkoutImportService>()
            .AddScoped<ExerciseInteractiveImport>().AddScoped<PRLab.Application.Features.Exercise.IExerciseImportService, ExerciseImportService>()
            .AddScoped<MovementInteractiveImport>().AddScoped<PRLab.Application.Features.Movement.IMovementImportService, MovementImportService>()
            .AddScoped<MuscleInteractiveImport>().AddScoped<PRLab.Application.Features.Muscle.IMuscleImportService, MuscleImportService>();


    public static IServiceCollection AddEquipmentInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<EquipmentInteractiveImport>().AddScoped<IEquipmentImportService, EquipmentImportService>();

    private static IServiceCollection AddMovementCategoryInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<MovementCategoryInteractiveImport>().AddScoped<IMovementCategoryImportService, MovementCategoryImportService>();

    public static IServiceCollection AddSelectedEntityExports(this IServiceCollection services) =>
        services
            .AddScoped<PRLab.Application.Features.EntityExport.IDatasetExportFormat, PRLab.ImportExport.Export.ImportJsonDatasetFormat>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Equipment>, EquipmentJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.MovementCategory>, MovementCategoryJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Muscle>, MuscleJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Movement>, MovementJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Exercise>, ExerciseJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Workout>, WorkoutJsonDataExporter>();

}
