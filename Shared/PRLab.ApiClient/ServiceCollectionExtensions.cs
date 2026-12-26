using Microsoft.Extensions.DependencyInjection;
using PRLab.ApiClient.Consumer;
using PRLab.ApiClient.Management;

namespace PRLab.ApiClient;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPRLabManagementClients(this IServiceCollection services, Uri baseAddress)
    {
        var address = NormalizeBaseAddress(baseAddress);
        services.AddHttpClient<IManagementDescriptionsClient, ManagementDescriptionsClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementEquipmentClient, ManagementEquipmentClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementExportsClient, ManagementExportsClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementExercisesClient, ManagementExercisesClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementMovementCategoriesClient, ManagementMovementCategoriesClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementMovementsClient, ManagementMovementsClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementMusclesClient, ManagementMusclesClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementSeedHistoryClient, ManagementSeedHistoryClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementUsersClient, ManagementUsersClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementVisibilityClient, ManagementVisibilityClient>(client => client.BaseAddress = address);
        services.AddHttpClient<IManagementWorkoutsClient, ManagementWorkoutsClient>(client => client.BaseAddress = address);
        return services;
    }

    public static IServiceCollection AddPRLabConsumerClients(this IServiceCollection services, Uri baseAddress)
    {
        var address = NormalizeBaseAddress(baseAddress);
        services.AddHttpClient<IConsumerEquipmentClient, ConsumerEquipmentClient>(client => client.BaseAddress = address);
        return services;
    }

    private static Uri NormalizeBaseAddress(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!address.IsAbsoluteUri ||
            address.Scheme is not ("http" or "https") ||
            address.Query.Length != 0 ||
            address.Fragment.Length != 0)
        {
            throw new ArgumentException("Use an absolute HTTP or HTTPS base address without a query or fragment.", nameof(address));
        }

        return address.AbsoluteUri.EndsWith('/') ? address : new Uri(address.AbsoluteUri + "/");
    }
}
