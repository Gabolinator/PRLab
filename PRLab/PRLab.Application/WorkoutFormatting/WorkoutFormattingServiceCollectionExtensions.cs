using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PRLab.Application.WorkoutFormatting;

public static class WorkoutFormattingServiceCollectionExtensions
{
    public static IServiceCollection AddWorkoutFormatting(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IWorkoutFormatter, PlainTextWorkoutFormatter>());
        services.TryAddSingleton<IWorkoutFormattingService, WorkoutFormattingService>();
        return services;
    }
}
