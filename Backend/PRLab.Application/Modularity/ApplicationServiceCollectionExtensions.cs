using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Modularity;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddPRLabApplication(this IServiceCollection services) =>
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssemblyContaining<EquipmentRequestHandler>());
}
