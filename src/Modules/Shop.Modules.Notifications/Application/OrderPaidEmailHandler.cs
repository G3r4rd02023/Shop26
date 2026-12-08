using Microsoft.Extensions.Logging;
using Shop.Contracts.Notifications;
using Shop.Contracts.Payments;
using Shop.BuildingBlocks.Events;

namespace Shop.Modules.Notifications.Application;

public sealed class OrderPaidEmailHandler(
    IEmailQueue cola,
    ILogger<OrderPaidEmailHandler> logger) : IIntegrationEventHandler<OrderPaid>
{
    public Task HandleAsync(OrderPaid integrationEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Pedido {Numero} pagado: se encola el email de confirmación.",
            integrationEvent.Number);

        var mensaje = OrderConfirmationEmailFactory.Create(
            OrderConfirmationDetailsFactory.Create(integrationEvent));

        if (string.IsNullOrWhiteSpace(mensaje.To))
        {
            logger.LogWarning(
                "El pedido {Numero} no tiene correo de destino; se omite el email de confirmación.",
                integrationEvent.Number);
            return Task.CompletedTask;
        }

        cola.Enqueue(mensaje);
        return Task.CompletedTask;
    }
}
