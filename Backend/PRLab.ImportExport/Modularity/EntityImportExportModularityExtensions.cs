using Microsoft.Extensions.DependencyInjection;
using PRLab.Formatting;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.ImportExport.Export;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.MovementCategory;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Models;
using PRLab.Formatting.Modularity;
using PRLab.Formatting.Presentation.Workout;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.Import;

namespace PRLab.ImportExport.Modularity;

public static class EntityImportExportModularityExtensions
{
    public static IServiceCollection AddInteractiveEntitiesImport(this IServiceCollection services) =>
        services.AddWorkoutFormatting().AddEquipmentInteractiveImport()
            .AddMovementCategoryInteractiveImport()
            .AddScoped<PRLab.Infrastructure.WorkoutImport.Materialization.WorkoutReviewProjector>()
            .AddScoped<PRLab.Application.Features.Workout.IWorkoutAnalysisService, WorkoutAnalysisService>()
            .AddScoped<PRLab.Application.Features.Workout.IWorkoutReviewFormattingService, WorkoutReviewFormattingService>()
            .AddScoped<WorkoutInteractiveImport>().AddScoped<PRLab.Application.Features.Workout.IWorkoutImportService, WorkoutImportService>()
            .AddScoped<ExerciseInteractiveImport>().AddScoped<PRLab.Application.Features.Exercise.IExerciseImportService, ExerciseImportService>()
            .AddScoped<MovementInteractiveImport>().AddScoped<PRLab.Application.Features.Movement.IMovementImportService, MovementImportService>()
            .AddScoped<MuscleInteractiveImport>().AddScoped<PRLab.Application.Features.Muscle.IMuscleImportService, MuscleImportService>();


    public static IServiceCollection AddEquipmentInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<EquipmentInteractiveImport>().AddScoped<IEquipmentImportService, EquipmentImportService>();

    private static IServiceCollection AddMovementCategoryInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<MovementCategoryInteractiveImport>().AddScoped<IMovementCategoryImportService, MovementCategoryImportService>();

    public static IServiceCollection AddSelectedEntityExports(this IServiceCollection services) =>
        services.AddWorkoutFormatting()
            .AddScoped<PRLab.Application.Features.EntityExport.IDatasetExportFormat, PRLab.ImportExport.Export.ImportJsonDatasetFormat>()
            .AddScoped<IDatasetExportFormat>(provider => CreateWorkoutDatasetFormat(provider, DocumentFormat.PlainText))
            .AddScoped<IDatasetExportFormat>(provider => CreateWorkoutDatasetFormat(provider, DocumentFormat.Markdown))
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Equipment>, EquipmentJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.MovementCategory>, MovementCategoryJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Muscle>, MuscleJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Movement>, MovementJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Exercise>, ExerciseJsonDataExporter>()
            .AddScoped<ISelectedEntityExporter<PRLab.Domain.Model.Entity.Workout>, WorkoutJsonDataExporter>();

    private static WorkoutDatasetFormat CreateWorkoutDatasetFormat(IServiceProvider provider, DocumentFormat format) =>
        new(provider.GetServices<IFormatter<WorkoutPresentation>>().Single(formatter => formatter.Format.Format == format),
            provider.GetRequiredService<IPresentationBuilder<WorkoutPresentationSource, WorkoutPresentation>>(),
            provider.GetRequiredService<IEquipmentRepository>(), provider.GetRequiredService<IExerciseRepository>(),
            provider.GetRequiredService<IMovementRepository>());
}
