using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.WorkoutFingerprinting;
using PRLab.Application.WorkoutImport;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.DuplicateDetection;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Persistence;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Infrastructure.WorkoutImport.Context;
using PRLab.Infrastructure.WorkoutImport.Extraction;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel;
using PRLab.Infrastructure.WorkoutImport.Interpretation;
using PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Infrastructure.WorkoutImport.Profile;

namespace PRLab.Infrastructure.Modularity;

public static class WorkoutImportModularityExtensions
{
    public static IServiceCollection AddWorkoutImport(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WorkoutImportOptions>(
            configuration.GetSection(
                WorkoutImportOptions.SectionName));

        return services
            .AddScoped<JsonWorkoutImportProfileProvider>()
            .AddScoped<IWorkoutImportProfileProvider>(services => services.GetRequiredService<JsonWorkoutImportProfileProvider>())
            .AddScoped<IWorkoutImportCatalogProvider, WorkoutImportCatalogProvider>()
            .AddScoped<WorkoutImportContextFactory>()
            .AddScoped<IWorkoutImportContextFactory>(services => services.GetRequiredService<WorkoutImportContextFactory>())
            .AddScoped<IWorkoutImportDraftNormalizer, WorkoutImportDraftNormalizer>()
            .AddScoped<IWorkoutImportDraftValidator, DeterministicWorkoutImportDraftValidator>()
            .AddScoped<IWorkoutImportMaterializer, WorkoutImportMaterializer>()
            .AddScoped<IWorkoutImportService, WorkoutImportService>()
            .AddSingleton<IWorkoutFingerprintService, WorkoutFingerprintService>()
            .AddScoped<IWorkoutImportDuplicateDetector, WorkoutImportDuplicateDetector>()
            .AddScoped<WorkoutImportPersistenceService>()
            .AddSourceExtraction()
            .AddSourceInterpretation();
    }

    public static IServiceCollection AddSourceExtraction(this IServiceCollection services)
    {
        return services
            .AddScoped<IWorkoutSourceExtractor, ExcelWorkoutSourceExtractor>()
            .AddScoped<IWorkoutImportExtractorCoordinator, WorkoutImportExtractorCoordinator>();
    }
    
    public static IServiceCollection AddSourceInterpretation(this IServiceCollection services)
    {
        return services
            .AddScoped<IWorkoutImportInterpreter, CoachExcelWorkoutImportInterpreter>()
            .AddScoped<IWorkoutImportInterpreterCoordinator, WorkoutImportInterpreterCoordinator>();
    }
}
