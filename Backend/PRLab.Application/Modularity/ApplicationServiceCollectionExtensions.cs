using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Interface.Visibility;
using PRLab.Application.Services.Visibility;

namespace PRLab.Application.Modularity;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddPRLabApplication(this IServiceCollection services) =>
        services
            .AddMediatR(configuration => configuration.RegisterServicesFromAssemblyContaining<EquipmentRequestHandler>())
            .AddScoped<IEntityVisibilityService, EntityVisibilityService>();
}
