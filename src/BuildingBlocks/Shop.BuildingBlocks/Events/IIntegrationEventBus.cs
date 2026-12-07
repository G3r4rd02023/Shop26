namespace Shop.BuildingBlocks.Events;

public interface IIntegrationEventBus
{
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default);
}
