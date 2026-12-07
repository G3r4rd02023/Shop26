using Microsoft.Extensions.DependencyInjection;
using Shop.BuildingBlocks.Events;

namespace Shop.BuildingBlocks;

public static class DependencyInjection
{
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
    {
        services.AddSingleton<IIntegrationEventBus, InMemoryIntegrationEventBus>();
        return services;
    }
}
