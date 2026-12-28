using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Formatters.Markdown;
using PRLab.Formatting.Formatters.PlainText;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Presentation.Workout;
using PRLab.Formatting.Services;

namespace PRLab.Formatting.Modularity;

public static class FormattingServiceCollectionExtensions
{
    public static IServiceCollection AddWorkoutFormatting(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormatter<WorkoutPresentation>, PlainTextWorkoutFormatter>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormatter<WorkoutPresentation>, MarkdownWorkoutFormatter>());
        services.TryAddSingleton<WorkoutPresentationBuilder>();
        services.TryAddSingleton<IPresentationBuilder<WorkoutPresentationSource, WorkoutPresentation>>(provider => provider.GetRequiredService<WorkoutPresentationBuilder>());
        services.TryAddSingleton<IFormattingService<WorkoutPresentation>, FormattingService<WorkoutPresentation>>();
        services.TryAddSingleton<IWorkoutFormattingService, WorkoutFormattingService>();
        return services;
    }
}
