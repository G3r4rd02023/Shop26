using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.BuildingBlocks.Events;

public sealed class InMemoryIntegrationEventBus(IServiceProvider serviceProvider) : IIntegrationEventBus
{
    private readonly ConcurrentDictionary<Type, List<Func<object, CancellationToken, Task>>> handlers = new();

    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (integrationEvent is null)
        {
            throw new ArgumentNullException(nameof(integrationEvent));
        }

        return PublishCoreAsync(integrationEvent, cancellationToken);
    }

    private async Task PublishCoreAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
    {
        var handlersForEvent = handlers.GetValueOrDefault(typeof(TEvent)) ?? [];
        foreach (var handler in handlersForEvent)
        {
            await handler(integrationEvent!, cancellationToken);
        }
    }

    /// <summary>
    /// Registra un manejador de eventos de integración. El bus es singleton y se registra
    /// como singleton, por lo que el registro debe ocurrir una sola vez al construir la aplicación.
    /// </summary>
    public void Register<TEvent, THandler>(Func<IServiceProvider, THandler> factory)
        where THandler : IIntegrationEventHandler<TEvent>
    {
        var eventHandlers = handlers.GetOrAdd(typeof(TEvent), _ => []);
        eventHandlers.Add(async (eventData, token) =>
        {
            var handler = factory(serviceProvider);
            await handler.HandleAsync((TEvent)eventData, token);
        });
    }
}

public interface IIntegrationEventHandler<in TEvent>
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);
}
