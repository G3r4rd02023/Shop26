using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shop.BuildingBlocks.Events;

namespace Shop.BuildingBlocks;

public static class DependencyInjection
{
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
    {
        services.TryAddSingleton<InMemoryIntegrationEventBus>();
        services.TryAddSingleton<IIntegrationEventBus>(provider =>
            provider.GetRequiredService<InMemoryIntegrationEventBus>());
        return services;
    }
}
