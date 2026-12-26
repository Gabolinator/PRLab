using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.MovementCategory;
using PRLab.ImportExport.Import;
using PRLab.ImportExport.FromJson;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Exercise;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Movement;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Muscle;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Workout;
using PRLab.Common.Logging;
using PRLab.ImportExport.Config;
using PRLab.ImportExport.Development.Factory;
using PRLab.ImportExport.Development.Factory.ExerciseFactory;
using PRLab.ImportExport.Development.Factory.MovementFactory;
using PRLab.ImportExport.Development.Factory.MuscleFactory;
using PRLab.ImportExport.Development.Factory.WorkoutFactory;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.Export;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.ImportExport.FromJson.Relations.Interface;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.Modularity;

public static class SeedingModularityExtensions
{
    public static IServiceCollection AddDataSeeding(
        this IServiceCollection services,
        IConfiguration configuration,
        IAppLogger logger)
    {
        var seedingOptions = configuration
            .GetSection("Seeding")
            .Get<SeedingOptions>();

        var options = seedingOptions ?? new SeedingOptions();
        
        logger.Log(@$"Seeding is Enabled : {options.SeedingEnabled} - to: {options.SeedFileDirectory}");
        
        return options.SeedingEnabled 
            ? services
            .AddSeedingConfig(options)
            .AddScoped<ISeedJsonSource, DirectorySeedJsonSource>()
            .AddSeedDataFactories(options, logger)
            .AddDataSeeders()
            .AddSeedExporters()
            : services;
    }

    public static IServiceCollection AddJsonSeedFactories(this IServiceCollection services)
    {
        return services.AddSeedRelationResolver()
                .AddScoped<IEquipmentSeedFactory, JsonEquipmentSeedFactory>()
                .AddScoped<IMovementCategorySeedFactory, JsonMovementCategorySeedFactory>()
                .AddScoped<IMuscleSeedFactory, JsonMuscleSeedFactory>()
                .AddScoped<IMuscleAntagonistSeedFactory, JsonMuscleSeedFactory>()
                .AddScoped<IMovementSeedFactory, JsonMovementSeedFactory>()
                .AddScoped<IExerciseSeedFactory, JsonExerciseSeedFactory>()
                .AddScoped<IWorkoutSeedFactory, JsonWorkoutSeedFactory>();
    }

    private static IServiceCollection AddSeedRelationResolver(
        this IServiceCollection services)
    {
        return services
            .AddScoped<IMuscleAntagonistSeedRelationResolver, MuscleAntagonistSeedRelationResolver>()
            .AddScoped<IMovementSeedRelationResolver, MovementSeedRelationResolver>()
            .AddScoped<IExerciseSeedRelationResolver, ExerciseSeedRelationResolver>()
            .AddScoped<IWorkoutSeedRelationResolver, WorkoutSeedRelationResolver>();

    }

    private static IServiceCollection AddSeedDataFactories(
        this IServiceCollection services,
        SeedingOptions options,
        IAppLogger logger)
    {
        logger.Log($"Adding Seeding Factory: {options.Source}");
        
        return options.Source switch
        {
            SeedingSource.JsonFiles => services.AddJsonSeedFactories(),

            SeedingSource.Factory => services
                .AddScoped<IEquipmentSeedFactory, DevelopmentEquipmentSeedFactory>()
                .AddScoped<IMuscleSeedFactory, DevelopmentMuscleSeedFactory>()
                .AddScoped<IMovementCategorySeedFactory, DevelopmentMovementCategorySeedFactory>()
                .AddScoped<IMuscleAntagonistSeedFactory, DevelopmentMuscleAntagonistSeedFactory>()
                .AddScoped<IMovementSeedFactory, DevelopmentMovementSeedFactory>()
                .AddScoped<IExerciseSeedFactory, DevelopmentExerciseSeedFactory>()
                .AddScoped<IWorkoutSeedFactory, DevelopmentWorkoutSeedFactory>(),
            _ => services
        };
    }

    public static IServiceCollection AddDataSeeders(this IServiceCollection services)
    {
        services.AddSeederIfFactoryExists<IEquipmentSeedFactory, EquipmentSeeder>();
        services.AddSeederIfFactoryExists<IMuscleSeedFactory, MuscleSeeder>();
        services.AddSeederIfFactoryExists<IMuscleAntagonistSeedFactory, MuscleAntagonistSeeder>();
        services.AddSeederIfFactoryExists<IMovementCategorySeedFactory, MovementCategorySeeder>();
        services.AddSeederIfFactoryExists<IMovementSeedFactory, MovementSeeder>();
        services.AddSeederIfFactoryExists<IExerciseSeedFactory, ExerciseSeeder>();
        services.AddSeederIfFactoryExists<IWorkoutSeedFactory, WorkoutSeeder>();
        
        services.AddScoped<IDataSeeder, EntityDataSeeder>();

        return services;
    }

    private static IServiceCollection AddSeederIfFactoryExists<TFactory, TSeeder>(
        this IServiceCollection services)
        where TFactory : class
        where TSeeder : class, IEntitySeeder
    {
        var factoryIsRegistered = services.Any(service =>
            service.ServiceType == typeof(TFactory));

        if (!factoryIsRegistered)
        {
            return services;
        }

        services.AddScoped<IEntitySeeder, TSeeder>();

        return services;
    }

    private static IServiceCollection AddSeedingConfig(
        this IServiceCollection services,
        SeedingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        services.AddSingleton(options);
        services.AddSingleton<ISeedingConfig, SeedingConfig>();

        return services;
    }

    public static IServiceCollection AddInteractiveEntitiesImport(this IServiceCollection services) =>
        services.AddEquipmentInteractiveImport()
            .AddMovementCategoryInteractiveImport()
            .AddScoped<WorkoutInteractiveImport>().AddScoped<PRLab.Application.Features.Workout.IWorkoutImportService, WorkoutImportService>()
            .AddScoped<ExerciseInteractiveImport>().AddScoped<PRLab.Application.Features.Exercise.IExerciseImportService, ExerciseImportService>()
            .AddScoped<MovementInteractiveImport>().AddScoped<PRLab.Application.Features.Movement.IMovementImportService, MovementImportService>()
            .AddScoped<MuscleInteractiveImport>().AddScoped<PRLab.Application.Features.Muscle.IMuscleImportService, MuscleImportService>();


    public static IServiceCollection AddEquipmentInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<EquipmentInteractiveImport>().AddScoped<IEquipmentImportService, EquipmentImportService>();

    private static IServiceCollection AddMovementCategoryInteractiveImport(this IServiceCollection services) =>
        services.AddScoped<MovementCategoryInteractiveImport>().AddScoped<IMovementCategoryImportService, MovementCategoryImportService>();

    public static IServiceCollection AddSelectedSeedExports(this IServiceCollection services) =>
        services
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.Equipment>, EquipmentJsonDataExporter>()
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.MovementCategory>, MovementCategoryJsonDataExporter>()
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.Muscle>, MuscleJsonDataExporter>()
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.Movement>, MovementJsonDataExporter>()
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.Exercise>, ExerciseJsonDataExporter>()
            .AddScoped<ISelectedSeedExporter<PRLab.Domain.Model.Entity.Workout>, WorkoutJsonDataExporter>();

    public static IServiceCollection AddSeedExporters(this IServiceCollection services)
    {
        services.AddScoped<ISeedDataExporter, EquipmentJsonDataExporter>()
            .AddScoped<ISeedDataExporter, MovementCategoryJsonDataExporter>()
            .AddScoped<ISeedDataExporter, MuscleJsonDataExporter>()
            .AddScoped<ISeedDataExporter, MovementJsonDataExporter>()
            .AddScoped<ISeedDataExporter, ExerciseJsonDataExporter>()
            .AddScoped<ISeedDataExporter, WorkoutJsonDataExporter>();
            
        services.AddScoped<ISeedDataExportOrchestrator, SeedDataExportOrchestrator>();

        return services;
    }
}