using Microsoft.Extensions.DependencyInjection;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Tests;

internal static class CatalogTestClients
{
    internal static void AddExerciseAndWorkoutTestClients(this IServiceCollection services)
    {
        services.AddSingleton(new HttpClient());
        services.AddSingleton<IManagementExercisesClient, ManagementExercisesClient>();
        services.AddSingleton<IManagementWorkoutsClient, ManagementWorkoutsClient>();
    }
}
